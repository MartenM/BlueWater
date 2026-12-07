using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Validators;

/// <summary>
/// Format/existence rules shared by the create and update content-node request validators. Rules that
/// depend on the node type or the tree (slug required per type, uniqueness, widening, cycles) live in
/// PageTreeService, because the update request doesn't carry the type.
/// </summary>
internal static class ContentNodeValidationRules
{
    public const string SlugPattern = "^[a-z0-9-]+$";
    public const string IconPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    public static void Apply<T>(
        AbstractValidator<T> validator,
        BluewaterContext db,
        Func<T, string> menuLabel,
        Func<T, string?> slug,
        Func<T, ContentVisibility> visibility,
        Func<T, string?> externalUrl,
        Func<T, string?> icon,
        Func<T, List<Guid>?> viewClusterIds,
        Func<T, List<Guid>?> editorClusterIds)
    {
        validator.RuleFor(x => menuLabel(x)).NotEmpty().MaximumLength(100).OverridePropertyName("MenuLabel");

        validator.RuleFor(x => slug(x))
            .MaximumLength(100)
            .Matches(SlugPattern).WithMessage("Slug may only contain lowercase letters, digits and hyphens.")
            .When(x => slug(x) != null)
            .OverridePropertyName("Slug");

        validator.RuleFor(x => visibility(x)).IsInEnum().OverridePropertyName("Visibility");

        validator.RuleFor(x => externalUrl(x))
            .MaximumLength(2000)
            .Must(BeHttpUrl).WithMessage("ExternalUrl must be an absolute http(s) URL.")
            .When(x => externalUrl(x) != null)
            .OverridePropertyName("ExternalUrl");

        validator.RuleFor(x => icon(x))
            .MaximumLength(64)
            .Matches(IconPattern).WithMessage("Icon must be a Lucide icon name: lowercase letters, digits and single hyphens (e.g. \"ship\").")
            .When(x => !string.IsNullOrEmpty(icon(x)))
            .OverridePropertyName("Icon");

        validator.RuleFor(x => viewClusterIds(x))
            .NotEmpty().WithMessage("A restricted node needs at least one view cluster.")
            .When(x => visibility(x) == ContentVisibility.Restricted)
            .OverridePropertyName("ViewClusterIds");

        validator.RuleFor(x => viewClusterIds(x))
            .MustAsync((ids, ct) => ClustersExist(db, ids, ct)).WithMessage("One or more view clusters do not exist.")
            .OverridePropertyName("ViewClusterIds");

        validator.RuleFor(x => editorClusterIds(x))
            .MustAsync((ids, ct) => ClustersExist(db, ids, ct)).WithMessage("One or more editor clusters do not exist.")
            .OverridePropertyName("EditorClusterIds");
    }

    private static bool BeHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static async Task<bool> ClustersExist(BluewaterContext db, List<Guid>? ids, CancellationToken ct)
    {
        if (ids == null || ids.Count == 0) return true;

        var distinct = ids.Distinct().ToList();
        return await db.MemberClusters.CountAsync(c => distinct.Contains(c.Id), ct) == distinct.Count;
    }
}
