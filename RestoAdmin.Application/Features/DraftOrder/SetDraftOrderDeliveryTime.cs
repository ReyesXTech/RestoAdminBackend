using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderDeliveryTimeCommand(Guid DraftOrderId, DateTime UtcTime) : IRequest;

public class SetDraftOrderDeliveryTimeValidator : AbstractValidator<SetDraftOrderDeliveryTimeCommand>
{
    private readonly IDateTimeProvider _dateTimeProvider;

    public SetDraftOrderDeliveryTimeValidator(IDateTimeProvider dateTimeProvider)
    {
        _dateTimeProvider = dateTimeProvider;

        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.UtcTime)
           .Must(BeValidDeliveryTime)
           .WithMessage("La hora de entrega debe ser futura y corresponder al día de hoy en Cuba.");
    }

    private bool BeValidDeliveryTime(DateTime utcTime)
    {
        var localTime = _dateTimeProvider.ConvertToLocal(utcTime);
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

        // Validación usando el provider
        var localTime = _dateTimeProvider.ConvertToLocal(request.UtcTime);
        var localNow = _dateTimeProvider.LocalNow;

        if (localTime <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localTime.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

        draft.SetDesiredDeliveryTime(request.UtcTime);
        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}