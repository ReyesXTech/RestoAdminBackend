using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record UpdateDraftOrderItemQuantityCommand(
    Guid DraftOrderId,
    Guid ProductId,
    int NewQuantity
) : IRequest;

public class UpdateDraftOrderItemQuantityValidator : AbstractValidator<UpdateDraftOrderItemQuantityCommand>
{
    public UpdateDraftOrderItemQuantityValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.NewQuantity).GreaterThan(0);
    }
}

public class UpdateDraftOrderItemQuantityHandler : IRequestHandler<UpdateDraftOrderItemQuantityCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public UpdateDraftOrderItemQuantityHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(UpdateDraftOrderItemQuantityCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        draft.UpdateItemQuantity(request.ProductId, request.NewQuantity);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}