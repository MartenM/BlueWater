using Bluewater.Core.Dto.AppSettings;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class UpdateSiteSettingsRequestValidator : AbstractValidator<UpdateSiteSettingsRequest>
{
    public UpdateSiteSettingsRequestValidator()
    {
        RuleFor(x => x.MaterialPlannerStartHour).InclusiveBetween(0, 23);
        RuleFor(x => x.MaterialPlannerEndHour).InclusiveBetween(1, 24);
        RuleFor(x => x.MaterialPlannerEndHour)
            .GreaterThan(x => x.MaterialPlannerStartHour)
            .WithMessage("Het einduur moet na het startuur liggen.");
    }
}
