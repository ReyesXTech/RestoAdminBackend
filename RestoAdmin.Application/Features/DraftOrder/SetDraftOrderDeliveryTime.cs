using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderDeliveryTimeCommand(Guid DraftOrderId, DateTime DeliveryTimeLocal) : IRequest;

public class SetDraftOrderDeliveryTimeValidator : AbstractValidator<SetDraftOrderDeliveryTimeCommand>
{
    private readonly IDateTimeProvider _dateTimeProvider;

    public SetDraftOrderDeliveryTimeValidator(IDateTimeProvider dateTimeProvider)
    {
        _dateTimeProvider = dateTimeProvider;

        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.DeliveryTimeLocal)
           .Must(BeValidDeliveryTime)
           .WithMessage("La hora de entrega debe ser futura y corresponder al día de hoy en Cuba.");
    }

    private bool BeValidDeliveryTime(DateTime localTime)
    {
        var localNow = _dateTimeProvider.LocalNow;
        return localTime > localNow && localTime.Date == localNow.Date;
    }
}


public class SetDraftOrderDeliveryTimeHandler : IRequestHandler<SetDraftOrderDeliveryTimeCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SetDraftOrderDeliveryTimeHandler(
        IDraftOrderRepository draftOrderRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _draftOrderRepository = draftOrderRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task Handle(SetDraftOrderDeliveryTimeCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        // Validación directa sobre hora local
        var localTime = request.DeliveryTimeLocal;
        var localNow = _dateTimeProvider.LocalNow;
        if (localTime <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localTime.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

        // Convertir a UTC para almacenar
        var utcTime = _dateTimeProvider.ConvertLocalToUtc(localTime);

        draft.SetDesiredDeliveryTime(utcTime);
        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}