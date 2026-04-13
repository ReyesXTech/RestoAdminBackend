using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.DraftOrder;

public record AddDraftOrderItemCommand(
    Guid DraftOrderId,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    string UnitPriceCurrency
) : IRequest;

public class AddDraftOrderItemValidator : AbstractValidator<AddDraftOrderItemCommand>
{
    public AddDraftOrderItemValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ProductName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPriceAmount).GreaterThan(0);
        RuleFor(x => x.UnitPriceCurrency).NotEmpty().Length(3);
    }
}

public class AddDraftOrderItemHandler : IRequestHandler<AddDraftOrderItemCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public AddDraftOrderItemHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(AddDraftOrderItemCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        var unitPrice = Money.Create(request.UnitPriceAmount, request.UnitPriceCurrency);
        draft.AddItem(request.ProductId, request.ProductName, request.Quantity, unitPrice);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}