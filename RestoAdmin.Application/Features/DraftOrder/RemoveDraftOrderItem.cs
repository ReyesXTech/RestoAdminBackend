using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record RemoveDraftOrderItemCommand(Guid DraftOrderId, Guid ProductId) : IRequest;

public class RemoveDraftOrderItemHandler : IRequestHandler<RemoveDraftOrderItemCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public RemoveDraftOrderItemHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(RemoveDraftOrderItemCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        draft.RemoveItem(request.ProductId);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}