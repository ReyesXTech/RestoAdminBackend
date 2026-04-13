using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Product;

public record GetProductByIdQuery(Guid Id) : IRequest<ProductResponse>;

public record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    string DetailedDescription,
    decimal PriceAmount,
    string PriceCurrency,
    ProductCategory Category,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductResponse>
{
    private readonly IProductRepository _productRepository;

    public GetProductByIdQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            throw new NotFoundException(nameof(Product), request.Id);

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.DetailedDescription,
            product.Price.Amount,
            product.Price.Currency,
            product.Category,
            product.ImageUrl,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc
        );
    }
}