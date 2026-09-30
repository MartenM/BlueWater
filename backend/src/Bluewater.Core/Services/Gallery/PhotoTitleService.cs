using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

public class PhotoTitleService : IPhotoTitleService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<ProposePhotoTitleRequest> _validator;

    public PhotoTitleService(BluewaterContext db, ICurrentUserService currentUser, IValidator<ProposePhotoTitleRequest> validator)
    {
        _db = db;
        _currentUser = currentUser;
        _validator = validator;
    }

    public async Task ProposeAsync(Guid photoId, ProposePhotoTitleRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);

        if (!await _db.Photos.VisiblePhotos(_currentUser).AnyAsync(x => x.Id == photoId && x.Status == PhotoStatus.Ready))
        {
            throw new BlueNotFoundException($"Photo '{photoId}' was not found.");
        }

        _db.PhotoTitles.Add(new PhotoTitle
        {
            Id = Guid.NewGuid(),
            PhotoId = photoId,
            Text = request.Text.Trim(),
            Status = ModerationStatus.Pending
        });
        await _db.SaveChangesAsync();
    }
}
