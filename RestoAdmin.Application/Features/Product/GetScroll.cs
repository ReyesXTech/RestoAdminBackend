using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Product;

public record GetProductsScrollQuery(
    int Page,
    int PageSize,
    string? SearchTerm,
    ProductCategory? Category,
    bool? IsActive
) : IRequest<PagedResult<ProductResponse>>;

public class GetProductsScrollQueryValidator : AbstractValidator<GetProductsScrollQuery>
{
    public GetProductsScrollQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class GetProductsScrollQueryHandler : IRequestHandler<GetProductsScrollQuery, PagedResult<ProductResponse>>
{
    private readonly IProductRepository _productRepository;

    public GetProductsScrollQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<PagedResult<ProductResponse>> Handle(GetProductsScrollQuery request, CancellationToken cancellationToken)
    {
        var paged = await _productRepository.GetPagedAsync(
            request.Page,
            request.PageSize,
            request.SearchTerm,
            request.Category,
            request.IsActive,
            cancellationToken);

        var items = paged.Items.Select(p => new ProductResponse(
            p.Id,
            p.Name,
            p.Description,
            p.DetailedDescription,
            p.Price.Amount,
            p.Price.Currency,
            p.Category,
            p.ImageUrl,
            p.IsActive,
            p.CreatedAtUtc,
            p.UpdatedAtUtc
        )).ToList();

        return new PagedResult<ProductResponse>(items, paged.TotalCount, paged.Page, paged.PageSize);
    }
}
