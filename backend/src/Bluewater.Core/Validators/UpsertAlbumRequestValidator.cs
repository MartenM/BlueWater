using Bluewater.Core.Dto.Gallery;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Validators;

public class UpsertAlbumRequestValidator : AbstractValidator<UpsertAlbumRequest>
{
    public UpsertAlbumRequestValidator(BluewaterContext db)
    {
        RuleFor(x => x.Title).NotEmpty()
            .MaximumLength(200);

        // Soft-deleted agenda items drop out of the query filter, so they can't be (re)linked.
        RuleFor(x => x.AgendaItemId)
            .MustAsync(async (agendaItemId, cancellationToken) =>
                agendaItemId is null || await db.AgendaItems.AnyAsync(x => x.Id == agendaItemId, cancellationToken))
            .WithMessage(x => $"AgendaItem '{x.AgendaItemId}' does not exist.");
    }
}
