using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Product;

public record CreateProductCommand(
    string Name,
    string Description,
    string DetailedDescription,
    decimal PriceAmount,
    Currency PriceCurrency,
    ProductCategory Category,
    string? ImageUrl,
    string? Tags = null,
    string? Allergens = null
) : IRequest<Guid>;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DetailedDescription).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.PriceAmount).GreaterThan(0);
        RuleFor(x => x.PriceCurrency).IsInEnum()
            .WithMessage("La moneda debe ser CUP, USD o EUR.");
        RuleFor(x => x.Category).IsInEnum()
            .WithMessage($"La categoría no es válida. Valores permitidos: {string.Join(", ", Enum.GetNames<ProductCategory>())}.");
        RuleFor(x => x.ImageUrl)
            .MaximumLength(500)
            .Must(url => string.IsNullOrWhiteSpace(url) ||
                         Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out var uri) &&
                         (uri.IsAbsoluteUri || url.StartsWith("/")))
            .WithMessage("La URL de la imagen no es válida.");
        RuleFor(x => x.Tags).MaximumLength(200);
        RuleFor(x => x.Allergens).MaximumLength(300);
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
        var existing = await _productRepository.GetByNameAsync(request.Name, cancellationToken);
        if (existing != null)
            throw new DomainException($"Ya existe un producto con el nombre '{request.Name}'.");

        var price = Money.Create(request.PriceAmount, request.PriceCurrency); //Actualmente se va a poner por defecto CUP, 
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

        product.UpdateTags(request.Tags, request.Allergens);

        return await _productRepository.CreateAsync(product, cancellationToken);
    }
}