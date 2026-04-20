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

        // Mapeo a DTO 
        return customers.Select(c => new CustomerDto(
            c.Id,
            c.FullName,
            c.Phone.Value,
            c.DefaultAddress.ToString() // o devolver objeto Address si el DTO lo soporta
        )).ToList();
    }
}

// DTO simple (puedes moverlo a Common/Models si se reutiliza)
public record CustomerDto(
    Guid Id,
    string FullName,
    string Phone,
    string DefaultAddress
);