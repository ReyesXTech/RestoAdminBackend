using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Product;

public record CreateProductCommand(
    string Name,
    string Description,
    string DetailedDescription,
    decimal PriceAmount,
    string PriceCurrency,
    ProductCategory Category,
    string? ImageUrl
) : IRequest<Guid>;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DetailedDescription).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.PriceAmount).GreaterThan(0);
        RuleFor(x => x.PriceCurrency).NotEmpty().Length(3);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.ImageUrl).MaximumLength(500);
    }
}

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly IProductRepository _productRepository;

    public CreateProductCommandHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var price = Money.Create(request.PriceAmount, request.PriceCurrency); //Actualmente se va a ponber por defecto CUP, 
                                                                              // pero se debe ampliar para poner precios en otras monedas
        var product = new Domain.Entities.Product(
            request.Name,
            request.Description,
            request.DetailedDescription,
            price,
            request.Category
        );

        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
            product.UpdateImage(request.ImageUrl);

        return await _productRepository.CreateAsync(product, cancellationToken);
    }
}