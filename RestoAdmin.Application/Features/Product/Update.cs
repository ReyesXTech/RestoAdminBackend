using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Product;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    string Description,
    string DetailedDescription,
    decimal PriceAmount,
    Currency PriceCurrency,
    ProductCategory Category,
    string? ImageUrl,
    bool? IsActive,
    string? Tags = null,
    string? Allergens = null
) : IRequest;

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DetailedDescription).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.PriceAmount).GreaterThan(0);
        RuleFor(x => x.PriceCurrency).IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.Tags).MaximumLength(200);
        RuleFor(x => x.Allergens).MaximumLength(300);
    }
}

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand>
{
    private readonly IProductRepository _productRepository;

    public UpdateProductCommandHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            throw new NotFoundException(nameof(Product), request.Id);

        var price = Money.Create(request.PriceAmount, request.PriceCurrency);

        product.UpdateDetails(
            request.Name,
            request.Description,
            request.DetailedDescription,
            price,
            request.Category
        );

        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
            product.UpdateImage(request.ImageUrl);

        product.UpdateTags(request.Tags, request.Allergens);

        if (request.IsActive.HasValue)
        {
            if (request.IsActive.Value)
                product.Enable();
            else
                product.Disable();
        }

        await _productRepository.UpdateAsync(product, cancellationToken);
    }
}