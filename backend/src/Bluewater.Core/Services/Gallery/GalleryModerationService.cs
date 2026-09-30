using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

/// <summary>
/// The moderation queue for tags and titles. Moderators see every pending item regardless of album
/// visibility (tags and titles can only be proposed on photos the submitter could see).
/// </summary>
public class GalleryModerationService : IGalleryModerationService
{
    private const string UnknownSubmitter = "Onbekend";

    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;

    public GalleryModerationService(BluewaterContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<ModerationQueueDto> GetQueueAsync()
    {
        var tags = await _db.PhotoTags
            .Where(x => x.Status == ModerationStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.PhotoId,
                x.Photo.ThumbnailFileId,
                AlbumTitle = x.Photo.Album.Title,
                x.User,
                x.CreatedAt,
                x.CreatedByUserId
            })
            .ToListAsync();

        var titles = await _db.PhotoTitles
            .Where(x => x.Status == ModerationStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.PhotoId,
                x.Photo.ThumbnailFileId,
                AlbumTitle = x.Photo.Album.Title,
                x.Text,
                CurrentApprovedTitle = x.Photo.Titles
                    .Where(t => t.Status == ModerationStatus.Approved)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                x.CreatedAt,
                x.CreatedByUserId
            })
            .ToListAsync();

        var submitterIds = tags.Select(x => x.CreatedByUserId)
            .Concat(titles.Select(x => x.CreatedByUserId))
            .Distinct()
            .ToList();
        var submitterNames = (await _db.Users.Where(x => submitterIds.Contains(x.Id)).ToListAsync())
            .ToDictionary(x => x.Id, x => x.Fullname);
        string SubmitterName(Guid id) => submitterNames.GetValueOrDefault(id, UnknownSubmitter);

        var tagGroups = tags
            .GroupBy(x => x.CreatedByUserId)
            .Select(g => new PendingTagGroupDto(
                g.Key,
                SubmitterName(g.Key),
                g.Select(x => new PendingTagDto(x.Id, x.PhotoId, x.ThumbnailFileId, x.AlbumTitle, x.User.Id, x.User.Fullname, x.CreatedAt)).ToList()))
            .OrderBy(x => x.SubmitterName)
            .ToList();

        var titleGroups = titles
            .GroupBy(x => x.CreatedByUserId)
            .Select(g => new PendingTitleGroupDto(
                g.Key,
                SubmitterName(g.Key),
                g.Select(x => new PendingTitleDto(x.Id, x.PhotoId, x.ThumbnailFileId, x.AlbumTitle, x.Text, x.CurrentApprovedTitle, x.CreatedAt)).ToList()))
            .OrderBy(x => x.SubmitterName)
            .ToList();

        return new ModerationQueueDto(tagGroups, titleGroups);
    }

    public async Task ReviewTagsAsync(ReviewRequest request)
    {
        var ids = request.Ids.Distinct().ToList();
        var tags = await _db.PhotoTags
            .Where(x => ids.Contains(x.Id) && x.Status == ModerationStatus.Pending)
            .ToListAsync();

        var photoIds = tags.Select(x => x.PhotoId).Distinct().ToList();
        var approved = (await _db.PhotoTags
                .Where(x => photoIds.Contains(x.PhotoId) && x.Status == ModerationStatus.Approved)
                .Select(x => new { x.PhotoId, x.UserId })
                .ToListAsync())
            .Select(x => (x.PhotoId, x.UserId))
            .ToHashSet();

        var now = DateTime.UtcNow;
        foreach (var tag in tags.OrderBy(x => ids.IndexOf(x.Id)))
        {
            // At most one approved tag per member per photo: a duplicate approval is rejected instead.
            tag.Status = request.Approve && approved.Add((tag.PhotoId, tag.UserId))
                ? ModerationStatus.Approved
                : ModerationStatus.Rejected;
            tag.ReviewedAt = now;
            tag.ReviewedByUserId = _currentUser.Id;
        }

        await _db.SaveChangesAsync();
    }

    public async Task ReviewTitlesAsync(ReviewRequest request)
    {
        var ids = request.Ids.Distinct().ToList();
        var titles = await _db.PhotoTitles
            .Where(x => ids.Contains(x.Id) && x.Status == ModerationStatus.Pending)
            .ToListAsync();

        var photoIds = titles.Select(x => x.PhotoId).Distinct().ToList();
        var approvedByPhoto = (await _db.PhotoTitles
                .Where(x => photoIds.Contains(x.PhotoId) && x.Status == ModerationStatus.Approved)
                .ToListAsync())
            .ToDictionary(x => x.PhotoId);

        var now = DateTime.UtcNow;
        // Processed in request order, so when a batch approves several titles for one photo the last one wins.
        foreach (var title in titles.OrderBy(x => ids.IndexOf(x.Id)))
        {
            if (request.Approve)
            {
                // Only one approved title per photo: approving supersedes the current one.
                if (approvedByPhoto.TryGetValue(title.PhotoId, out var previous))
                {
                    previous.Status = ModerationStatus.Rejected;
                    previous.ReviewedAt = now;
                    previous.ReviewedByUserId = _currentUser.Id;
                }

                approvedByPhoto[title.PhotoId] = title;
            }

            title.Status = request.Approve ? ModerationStatus.Approved : ModerationStatus.Rejected;
            title.ReviewedAt = now;
            title.ReviewedByUserId = _currentUser.Id;
        }

        await _db.SaveChangesAsync();
    }
}
