using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.Customer;

public record GetAllCustomersQuery : IRequest<IReadOnlyList<CustomerDto>>;

public class GetAllCustomersQueryHandler : IRequestHandler<GetAllCustomersQuery, IReadOnlyList<CustomerDto>>
{
    private readonly ICustomerRepository _customerRepository;

    public GetAllCustomersQueryHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<IReadOnlyList<CustomerDto>> Handle(GetAllCustomersQuery request, CancellationToken cancellationToken)
    {
        var customers = await _customerRepository.GetAllAsync(cancellationToken);
        var customerIds = customers.Select(c => c.Id).ToList();

        // Obtener el conteo de pedidos para cada cliente
        var orderCounts = await _customerRepository.GetOrderCountsAsync(customerIds, cancellationToken);

        return customers.Select(c => new CustomerDto(
            c.Id,
            c.FullName,
            c.Phone?.ToDisplayString(),
            c.DefaultAddress.ToString(),
            orderCounts.TryGetValue(c.Id, out var count) ? count : 0
        )).ToList();
    }
}

// DTO actualizado con OrderCount
public record CustomerDto(
    Guid Id,
    string FullName,
    string Phone,
    string DefaultAddress,
    int OrderCount
);