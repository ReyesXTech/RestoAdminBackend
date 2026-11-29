using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;

namespace RestoAdmin.Application.Features.Customer;

public record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerResponse>;

public record CustomerResponse(
    Guid Id,
    string FullName,
    string Phone,
    AddressDto Address,
    string FormattedAddress
);

public class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, CustomerResponse>
{
    private readonly ICustomerRepository _customerRepository;

    public GetCustomerByIdQueryHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<CustomerResponse> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(request.Id, cancellationToken);
        if (customer is null)
            throw new NotFoundException(nameof(Domain.Entities.Customer), request.Id);

        string city = string.IsNullOrWhiteSpace(customer.DefaultAddress.City) ? "La Habana" : customer.DefaultAddress.City;
        var addressDto = new AddressDto(
            city,       // con "La Habana" si es vacía
            customer.DefaultAddress.Municipality,
            customer.DefaultAddress.Street,
            customer.DefaultAddress.AdditionalInfo
        );

        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Phone?.ToDisplayString(),
            addressDto,
            addressDto.ToString()
        );
    }
}