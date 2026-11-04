using System.Text.Json;
using Bluewater.Core.Dto.Content;
using FluentValidation;

namespace Bluewater.Core.Validators;

/// <summary>Shape checks for a draft save; the document itself is whitelisted by PageContentValidator.</summary>
public class SavePageDraftRequestValidator : AbstractValidator<SavePageDraftRequest>
{
    public SavePageDraftRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content)
            .Must(c => c.ValueKind == JsonValueKind.Object)
            .WithMessage("Content must be a TipTap document object.");
    }
}
