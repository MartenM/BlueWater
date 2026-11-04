using Bluewater.Core.Dto.Content;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class MoveContentNodeRequestValidator : AbstractValidator<MoveContentNodeRequest>
{
    public MoveContentNodeRequestValidator()
    {
        RuleFor(x => x.Index).GreaterThanOrEqualTo(0);
    }
}
