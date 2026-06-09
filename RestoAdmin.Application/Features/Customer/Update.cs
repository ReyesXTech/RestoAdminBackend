using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Application.Common.Models;

namespace RestoAdmin.Application.Features.Customer;

public record UpdateCustomerCommand(
    string FullName,
    string Phone,
    AddressDto Address
) : IRequest;

public record UpdateCustomerBody(
    string FullName,
    AddressDto Address
);

public class UpdateCustomerCommandValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Address.City).MaximumLength(100);
        RuleFor(x => x.Address.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address.AdditionalInfo).MaximumLength(500);
    }
}

public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand>
{
    private readonly ICustomerRepository _customerRepository;

    public UpdateCustomerCommandHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task Handle(UpdateCustomerCommand request, CancellationToken ct)
    {
        // Se busca al cliente por teléfono
        var customer = await _customerRepository.GetByPhoneAsync(request.Phone, ct);
        if (customer is null)
            throw new NotFoundException(nameof(Customer), request.Phone);


        string city = string.IsNullOrWhiteSpace(request.Address.City) ? "La Habana" : request.Address.City;
        var name = request.FullName;
        var address = Address.Create(city, request.Address.Municipality, request.Address.Street, request.Address.AdditionalInfo);

        customer.UpdateContact(name, address);

        await _customerRepository.UpdateAsync(customer, ct);
    }
}