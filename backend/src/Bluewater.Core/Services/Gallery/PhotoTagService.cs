using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Dto.Profile;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

public class PhotoTagService : IPhotoTagService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserProfileService _userProfileService;

    public PhotoTagService(BluewaterContext db, ICurrentUserService currentUser, IUserProfileService userProfileService)
    {
        _db = db;
        _currentUser = currentUser;
        _userProfileService = userProfileService;
    }

    public async Task TagAsync(Guid photoId, TagPhotoRequest request)
    {
        if (!await _db.Photos.VisiblePhotos(_currentUser).AnyAsync(x => x.Id == photoId && x.Status == PhotoStatus.Ready))
        {
            throw new BlueNotFoundException($"Photo '{photoId}' was not found.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == request.UserId)
            ?? throw new BlueNotFoundException($"User '{request.UserId}' was not found.");

        // A rejected tag doesn't block: re-proposing creates a fresh pending tag.
        var existingStatus = await _db.PhotoTags
            .Where(x => x.PhotoId == photoId && x.UserId == request.UserId && x.Status != ModerationStatus.Rejected)
            .Select(x => (ModerationStatus?)x.Status)
            .FirstOrDefaultAsync();

        if (existingStatus == ModerationStatus.Approved)
        {
            throw new BlueValidationException($"{user.Fullname} staat al op deze foto.");
        }

        if (existingStatus == ModerationStatus.Pending)
        {
            throw new BlueValidationException($"{user.Fullname} is al gekoppeld aan deze foto en wacht op goedkeuring.");
        }

        _db.PhotoTags.Add(new PhotoTag
        {
            Id = Guid.NewGuid(),
            PhotoId = photoId,
            UserId = request.UserId,
            Status = ModerationStatus.Pending
        });
        await _db.SaveChangesAsync();
    }

    public Task RemoveOwnTagAsync(Guid photoId)
    {
        return RemoveTagAsync(photoId, _currentUser.Id);
    }

    public async Task RemoveTagAsync(Guid photoId, Guid userId)
    {
        var tags = await _db.PhotoTags
            .Where(x => x.PhotoId == photoId && x.UserId == userId && x.Status != ModerationStatus.Rejected)
            .ToListAsync();

        if (tags.Count == 0)
        {
            throw new BlueNotFoundException($"No tag for user '{userId}' on photo '{photoId}' was found.");
        }

        // Soft delete: the tag's history is kept.
        _db.PhotoTags.RemoveRange(tags);
        await _db.SaveChangesAsync();
    }

    public Task<List<ActiveMemberDto>> SearchMembersAsync(string? search, CancellationToken ct = default)
    {
        // Same search as the profile directory, exposed separately because taggers need not have ViewProfiles.
        return _userProfileService.SearchActiveAsync(search, ct);
    }
}
