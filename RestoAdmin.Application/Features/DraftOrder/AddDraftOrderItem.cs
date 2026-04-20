using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record AddDraftOrderItemCommand(
    Guid DraftOrderId,
    Guid ProductId,
    int Quantity
) : IRequest;

public class AddDraftOrderItemValidator : AbstractValidator<AddDraftOrderItemCommand>
{
    public AddDraftOrderItemValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public class AddDraftOrderItemHandler : IRequestHandler<AddDraftOrderItemCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;
    private readonly IProductRepository _productRepository;

    public AddDraftOrderItemHandler(
        IDraftOrderRepository draftOrderRepository,
        IProductRepository productRepository)
    {
        _draftOrderRepository = draftOrderRepository;
        _productRepository = productRepository;
    }

    public async Task Handle(AddDraftOrderItemCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(DraftOrder), request.DraftOrderId);

        var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null || !product.IsActive)
            throw new DomainException($"El producto con ID {request.ProductId} no existe o no está disponible.");

        draft.AddItem(product.Id, product.Name, request.Quantity, product.Price);
        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}