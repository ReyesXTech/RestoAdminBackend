using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.Customer;

public record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerResponse>;

public record CustomerResponse(
    Guid Id,
    string FullName,
    string Phone,
    string City,
    string Municipality,
    string MainStreet,
    string Street1,
    string? Street2,
    string HouseNumber,
    string? ApartmentNumber,
    string? AdditionalInfo,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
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

        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Phone.Value,
            customer.DefaultAddress.City,
            customer.DefaultAddress.Municipality,
            customer.DefaultAddress.MainStreet,
            customer.DefaultAddress.Street1,
            customer.DefaultAddress.Street2,
            customer.DefaultAddress.HouseNumber,
            customer.DefaultAddress.ApartmentNumber,
            customer.DefaultAddress.AdditionalInfo,
            customer.CreatedAtUtc,
            customer.UpdatedAtUtc
        );
    }
}