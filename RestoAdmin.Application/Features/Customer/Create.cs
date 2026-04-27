using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Customer;

public record CreateCustomerCommand(
    string FullName,
    string Phone,
    AddressDto Address
) : IRequest<Guid>;

public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("El nombre completo es requerido.")
            .MaximumLength(200);

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("El teléfono es requerido.");

        RuleFor(x => x.Address.City).MaximumLength(100);
        RuleFor(x => x.Address.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.Street).MaximumLength(500);
        RuleFor(x => x.Address.AdditionalInfo).MaximumLength(500);
    }
}

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Guid>
{
    private readonly ICustomerRepository _customerRepository;

    public CreateCustomerCommandHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        // Validar que no exista otro cliente con el mismo teléfono
        var existing = await _customerRepository.GetByPhoneAsync(request.Phone, cancellationToken);
        if (existing is not null)
            throw new ValidationException("Ya existe un cliente con ese número de teléfono.");

        // Crear Value Objects
        var phone = PhoneNumber.Create(request.Phone);

        string city = string.IsNullOrWhiteSpace(request.Address.City) ? "La Habana" : request.Address.City;

        var address = Address.Create(
            city,
            request.Address.Municipality,
            request.Address.Street,
            request.Address.AdditionalInfo
        );
        var customer = new RestoAdmin.Domain.Entities.Customer(request.FullName, phone, address);

        var id = await _customerRepository.CreateAsync(customer, cancellationToken);
        return id;
    }
}