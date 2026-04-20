using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderAddressCommand(
    Guid DraftOrderId,
    string City,
    string Municipality,
    string MainStreet,
    string Street1,
    string? Street2,
    string HouseNumber,
    string? ApartmentNumber,
    string? AdditionalInfo
) : IRequest;

public class SetDraftOrderAddressValidator : AbstractValidator<SetDraftOrderAddressCommand>
{
    public SetDraftOrderAddressValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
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

public class SetDraftOrderAddressHandler : IRequestHandler<SetDraftOrderAddressCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public SetDraftOrderAddressHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(SetDraftOrderAddressCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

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

        draft.SetDeliveryAddress(address);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}