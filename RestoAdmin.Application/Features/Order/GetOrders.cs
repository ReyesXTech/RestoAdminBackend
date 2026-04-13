using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Order;

public record GetOrdersQuery(
    int Page,
    int PageSize,
    DateTime? FromDate,
    DateTime? ToDate,
    string? SearchTerm,
    OrderStatus? Status,
    bool? OnlyTodayPendingReady = null
) : IRequest<PagedResult<OrderListItemDto>>;

public class GetOrdersQueryValidator : AbstractValidator<GetOrdersQuery>
{
    public GetOrdersQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, PagedResult<OrderListItemDto>>
{
    private readonly IOrderRepository _orderRepository;

    public GetOrdersQueryHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<PagedResult<OrderListItemDto>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        return await _orderRepository.GetOrdersAsync(
            request.Page,
            request.PageSize,
            request.FromDate,
            request.ToDate,
            request.SearchTerm,
            request.Status,
            request.OnlyTodayPendingReady,
            cancellationToken);
    }
}