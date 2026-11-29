using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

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
        // 1. Validar formato del teléfono
        PhoneNumber phoneNumber;
        try
        {
            phoneNumber = PhoneNumber.Create(request.Phone);
        }
        catch (DomainValidationException ex)
        {
            throw new ValidationException(ex.Message);
        }

        var customer = await _customerRepository.GetByPhoneAsync(request.Phone, cancellationToken);

        if (customer is null)
            throw new NotFoundException(nameof(Customer), phoneNumber.Value);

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