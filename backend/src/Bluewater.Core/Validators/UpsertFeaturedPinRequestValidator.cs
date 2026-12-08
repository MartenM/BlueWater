using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Services.Featured;
using FluentValidation;

namespace Bluewater.Core.Validators;

public class UpsertFeaturedPinRequestValidator : AbstractValidator<UpsertFeaturedPinRequest>
{
    public UpsertFeaturedPinRequestValidator(IEnumerable<IFeaturedContentSource> sources)
    {
        var byType = sources.ToDictionary(x => x.Type);

        RuleFor(x => x.ContentType).IsInEnum();
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);

        RuleFor(x => x.ExpiresAt)
            .GreaterThan(x => x.StartsAt!.Value)
            .When(x => x.StartsAt is not null && x.ExpiresAt is not null)
            .WithMessage("De einddatum moet na de startdatum liggen.");

        // Existence regardless of the editor's own visibility: a pin to members-only content is fine,
        // the block itself hides it from visitors who can't see it.
        RuleFor(x => x.ContentId)
            .MustAsync(async (request, contentId, _) =>
                byType.TryGetValue(request.ContentType, out var source) &&
                (await source.GetTitlesAsync([contentId])).ContainsKey(contentId))
            .WithMessage(x => $"{x.ContentType} '{x.ContentId}' does not exist.");
    }
}
