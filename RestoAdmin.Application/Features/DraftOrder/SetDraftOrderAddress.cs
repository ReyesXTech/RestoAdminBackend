using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderAddressCommand(
    Guid DraftOrderId,
    AddressDto Address
) : IRequest;

public class SetDraftOrderAddressValidator : AbstractValidator<SetDraftOrderAddressCommand>
{
    public SetDraftOrderAddressValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.Address.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address.Municipality).MaximumLength(100);
        RuleFor(x => x.Address.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address.AdditionalInfo).MaximumLength(500);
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


        string city = string.IsNullOrWhiteSpace(request.Address.City) ? "La Habana" : request.Address.City;
        var address = Address.Create(
            city,
            request.Address.Municipality,
            request.Address.Street,
            request.Address.AdditionalInfo
            );

        draft.SetDeliveryAddress(address);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}