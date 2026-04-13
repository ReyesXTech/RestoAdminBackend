using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.Customer;

public record GetCustomerByPhoneQuery(string Phone) : IRequest<CustomerResponse?>;

public class GetCustomerByPhoneQueryValidator : AbstractValidator<GetCustomerByPhoneQuery>
{
    public GetCustomerByPhoneQueryValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().WithMessage("El número de teléfono es requerido.");
    }
}

public class GetCustomerByPhoneQueryHandler : IRequestHandler<GetCustomerByPhoneQuery, CustomerResponse?>
{
    private readonly ICustomerRepository _customerRepository;

    public GetCustomerByPhoneQueryHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<CustomerResponse?> Handle(GetCustomerByPhoneQuery request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByPhoneAsync(request.Phone, cancellationToken);
        if (customer is null)
            return null;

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