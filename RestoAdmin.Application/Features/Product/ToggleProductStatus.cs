using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;


namespace RestoAdmin.Application.Features.Product;

public record ToggleProductStatusCommand(Guid Id, bool IsActive) : IRequest;

public class ToggleProductStatusCommandValidator : AbstractValidator<ToggleProductStatusCommand>
{
    public ToggleProductStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public class ToggleProductStatusCommandHandler : IRequestHandler<ToggleProductStatusCommand>
{
    private readonly IProductRepository _productRepository;

    public ToggleProductStatusCommandHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task Handle(ToggleProductStatusCommand request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            throw new NotFoundException(nameof(Product), request.Id);

        if (request.IsActive)
            product.Enable();
        else
            product.Disable();

        await _productRepository.UpdateAsync(product, cancellationToken);
    }
}