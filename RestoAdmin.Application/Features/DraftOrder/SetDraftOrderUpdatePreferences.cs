using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderUpdatePreferencesCommand(
    Guid DraftOrderId,
    bool UpdateName,
    bool UpdateAddress
) : IRequest;

public class SetDraftOrderUpdatePreferencesHandler : IRequestHandler<SetDraftOrderUpdatePreferencesCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public SetDraftOrderUpdatePreferencesHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(SetDraftOrderUpdatePreferencesCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        draft.SetUpdatePreferences(request.UpdateName, request.UpdateAddress);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}