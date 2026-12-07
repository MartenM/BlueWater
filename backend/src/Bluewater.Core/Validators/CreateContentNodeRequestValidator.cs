using Bluewater.Core.Dto.Content;
using Bluewater.Infra.Context;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class CreateContentNodeRequestValidator : AbstractValidator<CreateContentNodeRequest>
{
    public CreateContentNodeRequestValidator(BluewaterContext db)
    {
        RuleFor(x => x.Type).IsInEnum();

        ContentNodeValidationRules.Apply(this, db,
            x => x.MenuLabel, x => x.Slug, x => x.Visibility, x => x.ExternalUrl, x => x.Icon,
            x => x.ViewClusterIds, x => x.EditorClusterIds);
    }
}
