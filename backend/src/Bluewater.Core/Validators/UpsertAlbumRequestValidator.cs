using Bluewater.Core.Dto.Gallery;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class UpsertAlbumRequestValidator : AbstractValidator<UpsertAlbumRequest>
{
    public UpsertAlbumRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty()
            .MaximumLength(200);
    }
}
