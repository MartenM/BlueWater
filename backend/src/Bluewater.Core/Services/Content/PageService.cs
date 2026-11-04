using System.Text.Json;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Content.Components;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

/// <summary>
/// Draft semantics: <see cref="ContentNode.DraftContentJson"/> null means "no pending changes" (the working
/// copy equals the latest revision). Saving a draft identical to the latest revision clears it again, and
/// publishing appends a revision and clears the draft.
/// </summary>
public class PageService : IPageService
{
    private readonly BluewaterContext _db;
    private readonly IContentAccessService _access;
    private readonly ICurrentUserService _currentUser;
    private readonly PageContentValidator _contentValidator;
    private readonly PageComponentRegistry _components;
    private readonly IValidator<SavePageDraftRequest> _draftValidator;
    private readonly IFileStorageService _fileStorage;

    public PageService(
        BluewaterContext db,
        IContentAccessService access,
        ICurrentUserService currentUser,
        PageContentValidator contentValidator,
        PageComponentRegistry components,
        IValidator<SavePageDraftRequest> draftValidator,
        IFileStorageService fileStorage)
    {
        _db = db;
        _access = access;
        _currentUser = currentUser;
        _contentValidator = contentValidator;
        _components = components;
        _draftValidator = draftValidator;
        _fileStorage = fileStorage;
    }

    public async Task<PageLookupResultDto> GetByPathAsync(string path)
    {
        var normalizedPath = path.Trim().Trim('/');
        var ctx = await _access.GetContextAsync();

        var node = ctx.Tree.FindBySlugPath(normalizedPath);
        if (node is not { Type: ContentNodeType.Page })
        {
            var redirectTo = await FindRedirectAsync(ctx, normalizedPath);
            if (redirectTo != null) return new PageLookupResultDto(null, redirectTo);
            throw NotFound(normalizedPath);
        }

        EnsureCanView(ctx, node.Id);

        var latest = await LatestRevisionAsync(node.Id);
        var canEdit = ctx.CanEdit(node.Id);
        if (latest == null && !canEdit) throw NotFound(normalizedPath);

        var view = await BuildViewAsync(ctx, node, latest?.Title ?? node.MenuLabel,
            latest?.ContentJson ?? PageDocument.EmptyJson, isPublished: latest != null);
        return new PageLookupResultDto(view, null);
    }

    public async Task<PageDraftDto> GetDraftAsync(Guid nodeId)
    {
        var (ctx, entity) = await LoadEditableAsync(nodeId);
        return await ToDraftDtoAsync(ctx, entity);
    }

    public async Task<PageDraftDto> SaveDraftAsync(Guid nodeId, SavePageDraftRequest request)
    {
        await _draftValidator.ValidateAndThrowAsync(request);
        var (ctx, entity) = await LoadEditableAsync(nodeId);

        var content = await _contentValidator.ValidateAsync(nodeId, request.Content.GetRawText());
        var title = request.Title.Trim();

        var latest = await LatestRevisionAsync(nodeId);
        if (latest != null && latest.Title == title && latest.ContentJson == content)
        {
            ClearDraft(entity);
        }
        else
        {
            entity.DraftTitle = title;
            entity.DraftContentJson = content;
            entity.DraftUpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return await ToDraftDtoAsync(ctx, entity);
    }

    public async Task<PageDraftDto> DiscardDraftAsync(Guid nodeId)
    {
        var (ctx, entity) = await LoadEditableAsync(nodeId);

        if (await LatestRevisionAsync(nodeId) == null)
        {
            // Never published: there's nothing to fall back to, so start over from an empty page.
            entity.DraftTitle = entity.MenuLabel;
            entity.DraftContentJson = PageDocument.EmptyJson;
            entity.DraftUpdatedAt = DateTime.UtcNow;
        }
        else
        {
            ClearDraft(entity);
        }

        await _db.SaveChangesAsync();
        return await ToDraftDtoAsync(ctx, entity);
    }

    public async Task<PageViewDto> GetDraftPreviewAsync(Guid nodeId)
    {
        var (ctx, entity) = await LoadEditableAsync(nodeId);
        var latest = await LatestRevisionAsync(nodeId);
        var (title, content) = WorkingCopy(entity, latest);

        return await BuildViewAsync(ctx, ctx.Tree.Find(nodeId)!, title, content, isPublished: latest != null);
    }

    public async Task<PageRevisionSummaryDto> PublishAsync(Guid nodeId)
    {
        var (_, entity) = await LoadEditableAsync(nodeId);
        if (entity.DraftContentJson == null)
            throw new BlueValidationException("Er zijn geen wijzigingen om te publiceren.");

        // Re-validate: referenced groups/assets may have changed since the draft was saved.
        var content = await _contentValidator.ValidateAsync(nodeId, entity.DraftContentJson);
        var number = (await _db.PageRevisions.Where(r => r.ContentNodeId == nodeId).MaxAsync(r => (int?)r.Number) ?? 0) + 1;

        var revision = new PageRevision
        {
            Id = Guid.NewGuid(),
            ContentNodeId = nodeId,
            Number = number,
            Title = entity.DraftTitle ?? entity.MenuLabel,
            ContentJson = content,
            PublishedAt = DateTime.UtcNow,
            PublishedByUserId = _currentUser.Id == Guid.Empty ? null : _currentUser.Id,
        };
        _db.PageRevisions.Add(revision);
        ClearDraft(entity);
        await _db.SaveChangesAsync();

        var names = await UserNamesAsync([revision.PublishedByUserId]);
        return new PageRevisionSummaryDto(revision.Id, revision.Number, revision.Title, revision.PublishedAt,
            NameOf(names, revision.PublishedByUserId), IsCurrent: true);
    }

    public async Task<List<PageRevisionSummaryDto>> ListRevisionsAsync(Guid nodeId)
    {
        await LoadEditableAsync(nodeId);

        var revisions = await _db.PageRevisions
            .Where(r => r.ContentNodeId == nodeId)
            .OrderByDescending(r => r.Number)
            .Select(r => new { r.Id, r.Number, r.Title, r.PublishedAt, r.PublishedByUserId })
            .ToListAsync();

        var names = await UserNamesAsync(revisions.Select(r => r.PublishedByUserId));
        return revisions
            .Select((r, i) => new PageRevisionSummaryDto(r.Id, r.Number, r.Title, r.PublishedAt, NameOf(names, r.PublishedByUserId), i == 0))
            .ToList();
    }

    public async Task<PageRevisionDto> GetRevisionAsync(Guid nodeId, Guid revisionId)
    {
        await LoadEditableAsync(nodeId);
        var revision = await FindRevisionAsync(nodeId, revisionId);
        var names = await UserNamesAsync([revision.PublishedByUserId]);

        return new PageRevisionDto(revision.Id, revision.Number, revision.Title,
            PageDocument.ToElement(revision.ContentJson),
            await _components.ResolveAsync(revision.ContentJson),
            revision.PublishedAt, NameOf(names, revision.PublishedByUserId));
    }

    public async Task<PageDraftDto> RestoreRevisionToDraftAsync(Guid nodeId, Guid revisionId)
    {
        var (ctx, entity) = await LoadEditableAsync(nodeId);
        var revision = await FindRevisionAsync(nodeId, revisionId);
        var latest = await LatestRevisionAsync(nodeId);

        if (latest?.Id == revision.Id)
        {
            ClearDraft(entity);
        }
        else
        {
            // Not re-validated here: publishing validates again, and the editor may fix stale settings first.
            entity.DraftTitle = revision.Title;
            entity.DraftContentJson = revision.ContentJson;
            entity.DraftUpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return await ToDraftDtoAsync(ctx, entity);
    }

    public async Task<(StoredFile Metadata, Stream Content)> GetMemberPictureAsync(Guid nodeId, Guid userId)
    {
        var ctx = await _access.GetContextAsync();
        var node = ctx.Tree.Find(nodeId);
        if (node is not { Type: ContentNodeType.Page } || !ctx.CanView(nodeId))
            throw new BlueNotFoundException("Picture not found.");

        var contents = new List<string>();
        var latest = await LatestRevisionAsync(nodeId);
        if (latest != null) contents.Add(latest.ContentJson);
        if (ctx.CanEdit(nodeId))
        {
            var draft = await _db.ContentNodes.Where(n => n.Id == nodeId).Select(n => n.DraftContentJson).FirstOrDefaultAsync();
            if (draft != null) contents.Add(draft);
        }

        var shown = false;
        foreach (var content in contents)
        {
            var data = await _components.ResolveAsync(content);
            if (data.Values.Any(d => d.MemberList?.Members.Any(m => m.UserId == userId && m.HasPhoto) == true))
            {
                shown = true;
                break;
            }
        }

        if (!shown) throw new BlueNotFoundException("Picture not found.");

        var fileId = await _db.Users.Where(u => u.Id == userId).Select(u => u.ProfilePictureFileId).FirstOrDefaultAsync()
            ?? throw new BlueNotFoundException("Picture not found.");
        return await _fileStorage.RetrieveAsync(fileId);
    }

    // --- helpers -------------------------------------------------------------------------------

    private static void EnsureCanView(ContentAccessContext ctx, Guid nodeId)
    {
        if (ctx.CanView(nodeId)) return;
        if (!ctx.IsAuthenticated) throw new UnauthorizedAccessException("Log in om deze pagina te bekijken.");
        throw new BlueNotFoundException("Page not found.");
    }

    private async Task<string?> FindRedirectAsync(ContentAccessContext ctx, string path)
    {
        var now = DateTime.UtcNow;
        var targetId = await _db.PageRedirects
            .Where(r => r.OldPath == path && r.ExpiresAt > now)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => (Guid?)r.ContentNodeId)
            .FirstOrDefaultAsync();

        if (targetId == null || ctx.Tree.Find(targetId.Value) is not { Type: ContentNodeType.Page }) return null;

        // Same access rules as the target itself, so a redirect never reveals where a hidden page went.
        EnsureCanView(ctx, targetId.Value);
        return ctx.Tree.PageHref(targetId.Value);
    }

    private async Task<(ContentAccessContext Ctx, ContentNode Entity)> LoadEditableAsync(Guid nodeId)
    {
        var ctx = await _access.GetContextAsync();
        if (ctx.Tree.Find(nodeId) is not { Type: ContentNodeType.Page } || !ctx.CanEdit(nodeId))
            throw new BlueNotFoundException($"Page '{nodeId}' was not found.");

        var entity = await _db.ContentNodes.FirstAsync(n => n.Id == nodeId);
        return (ctx, entity);
    }

    private async Task<PageViewDto> BuildViewAsync(ContentAccessContext ctx, ContentTreeNode node, string title, string content, bool isPublished)
    {
        var canEdit = ctx.CanEdit(node.Id);

        var breadcrumbs = ctx.Tree.SelfAndAncestors(node.Id)
            .Reverse()
            .Select(n => new PageBreadcrumbDto(n.MenuLabel, ctx.Tree.Href(n.Id)))
            .ToList();

        var children = new List<PageChildDto>();
        foreach (var child in ctx.Tree.ChildrenOf(node.Id))
        {
            if (child.Type == ContentNodeType.Group || !ctx.CanView(child.Id)) continue;
            if (child.Type == ContentNodeType.Page && !child.IsPublished && !ctx.CanEdit(child.Id)) continue;
            if (child.Type == ContentNodeType.BuiltIn
                && (BuiltInRouteRegistry.Find(child.BuiltInRouteKey) is not { } route || !ctx.CanOpen(route))) continue;

            var href = ctx.Tree.Href(child.Id);
            if (href != null) children.Add(new PageChildDto(child.Id, child.MenuLabel, href, child.Type));
        }

        return new PageViewDto(
            node.Id,
            title,
            ctx.Tree.PageHref(node.Id) ?? string.Empty,
            PageDocument.ToElement(content),
            await _components.ResolveAsync(content),
            breadcrumbs,
            children,
            isPublished,
            canEdit,
            canEdit && node.HasDraft);
    }

    private async Task<PageDraftDto> ToDraftDtoAsync(ContentAccessContext ctx, ContentNode entity)
    {
        var latest = await LatestRevisionAsync(entity.Id);
        var (title, content) = WorkingCopy(entity, latest);

        return new PageDraftDto(
            entity.Id,
            title,
            PageDocument.ToElement(content),
            entity.DraftContentJson != null,
            latest != null,
            latest?.Number,
            entity.DraftUpdatedAt,
            ctx.Tree.PageHref(entity.Id) ?? string.Empty);
    }

    private static (string Title, string Content) WorkingCopy(ContentNode entity, PageRevision? latest) =>
        entity.DraftContentJson != null
            ? (entity.DraftTitle ?? entity.MenuLabel, entity.DraftContentJson)
            : (latest?.Title ?? entity.MenuLabel, latest?.ContentJson ?? PageDocument.EmptyJson);

    private static void ClearDraft(ContentNode entity)
    {
        entity.DraftTitle = null;
        entity.DraftContentJson = null;
        entity.DraftUpdatedAt = null;
    }

    private Task<PageRevision?> LatestRevisionAsync(Guid nodeId) =>
        _db.PageRevisions.AsNoTracking()
            .Where(r => r.ContentNodeId == nodeId)
            .OrderByDescending(r => r.Number)
            .FirstOrDefaultAsync();

    private async Task<PageRevision> FindRevisionAsync(Guid nodeId, Guid revisionId) =>
        await _db.PageRevisions.AsNoTracking().FirstOrDefaultAsync(r => r.Id == revisionId && r.ContentNodeId == nodeId)
        ?? throw new BlueNotFoundException($"Revision '{revisionId}' was not found.");

    private async Task<Dictionary<Guid, string>> UserNamesAsync(IEnumerable<Guid?> ids)
    {
        var distinct = ids.OfType<Guid>().Distinct().ToList();
        if (distinct.Count == 0) return [];

        var users = await _db.Users.Where(u => distinct.Contains(u.Id))
            .Select(u => new { u.Id, u.Firstname, u.SurnamePrefix, u.Surname, u.UserName })
            .ToListAsync();

        return users.ToDictionary(u => u.Id, u =>
        {
            var name = string.IsNullOrEmpty(u.SurnamePrefix) ? $"{u.Firstname} {u.Surname}" : $"{u.Firstname} {u.SurnamePrefix} {u.Surname}";
            return string.IsNullOrWhiteSpace(name) ? u.UserName ?? string.Empty : name.Trim();
        });
    }

    private static string? NameOf(Dictionary<Guid, string> names, Guid? id) =>
        id != null && names.TryGetValue(id.Value, out var name) ? name : null;

    private static BlueNotFoundException NotFound(string path) => new($"Page '/{path}' was not found.");
}
