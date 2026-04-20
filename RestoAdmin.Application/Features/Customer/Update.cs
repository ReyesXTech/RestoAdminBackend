using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Customer;

public record UpdateCustomerCommand(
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
    string? AdditionalInfo
) : IRequest;

public class UpdateCustomerCommandValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty();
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

public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand>
{
    private readonly ICustomerRepository _customerRepository;

    public UpdateCustomerCommandHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(request.Id, cancellationToken);
        if (customer is null)
            throw new NotFoundException(nameof(Customer), request.Id);

        // Verificar si el teléfono cambió y si el nuevo ya existe en otro cliente
        if (customer.Phone.Value != request.Phone)
        {
            var existingWithPhone = await _customerRepository.GetByPhoneAsync(request.Phone, cancellationToken);
            if (existingWithPhone is not null && existingWithPhone.Id != request.Id)
                throw new ValidationException("Ya existe otro cliente con ese número de teléfono.");
        }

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

        customer.UpdateName(request.FullName);
        customer.UpdateContact(phone, address);

        await _customerRepository.UpdateAsync(customer, cancellationToken);
    }
}