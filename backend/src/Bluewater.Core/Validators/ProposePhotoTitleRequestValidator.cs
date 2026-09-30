using Bluewater.Core.Dto.Gallery;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class ProposePhotoTitleRequestValidator : AbstractValidator<ProposePhotoTitleRequest>
{
    public ProposePhotoTitleRequestValidator()
    {
        RuleFor(x => x.Text)
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage("Titel is verplicht.")
            .Must(text => text == null || text.Trim().Length <= 200)
            .WithMessage("Titel mag maximaal 200 tekens lang zijn.");
    }
}
