using Bluewater.Core.Dto.Content;
using Bluewater.Infra.Context;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class UpdateContentNodeSettingsRequestValidator : AbstractValidator<UpdateContentNodeSettingsRequest>
{
    public UpdateContentNodeSettingsRequestValidator(BluewaterContext db)
    {
        ContentNodeValidationRules.Apply(this, db,
            x => x.MenuLabel, x => x.Slug, x => x.Visibility, x => x.ExternalUrl, x => x.Icon,
            x => x.ViewClusterIds, x => x.EditorClusterIds);
    }
}
