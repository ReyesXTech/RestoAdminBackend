using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Customer;

public record CreateCustomerCommand(
    string FullName,
    string Phone,
    string City,
    string Municipality,
    string MainStreet,
    string Street1,
    string? Street2,
    string HouseNumber,
    string? ApartmentNumber,
    string? AdditionalInfo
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

        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MainStreet).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Street1)
            .MaximumLength(200);
        RuleFor(x => x.Street2)
            .MaximumLength(200);

        // Al menos una calle no vacía
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Street1) || !string.IsNullOrWhiteSpace(x.Street2))
            .WithMessage("Debe proporcionar al menos una calle (Calle 1 o Calle 2).");
        RuleFor(x => x.HouseNumber)
            .NotEmpty().MaximumLength(50)
            .Matches(@"\d").WithMessage("El número de casa debe contener al menos un número.");

        RuleFor(x => x.ApartmentNumber)
            .MaximumLength(50)
            .Matches(@"\d").When(x => !string.IsNullOrEmpty(x.ApartmentNumber))
            .WithMessage("El número de apartamento debe contener al menos un número.");
        RuleFor(x => x.AdditionalInfo).MaximumLength(500);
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
        var address = Address.Create(
            request.MainStreet,
            request.City,
            request.Municipality,
            request.Street1,
            request.Street2,
            request.HouseNumber,
            request.ApartmentNumber,
            request.AdditionalInfo
        );

        var customer = new RestoAdmin.Domain.Entities.Customer(request.FullName, phone, address);

        var id = await _customerRepository.CreateAsync(customer, cancellationToken);
        return id;
    }
}