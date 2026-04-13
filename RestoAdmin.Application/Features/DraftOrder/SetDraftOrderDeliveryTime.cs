using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderDeliveryTimeCommand(Guid DraftOrderId, DateTime UtcTime) : IRequest;

public class SetDraftOrderDeliveryTimeValidator : AbstractValidator<SetDraftOrderDeliveryTimeCommand>
{
    public SetDraftOrderDeliveryTimeValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.UtcTime).GreaterThan(DateTime.UtcNow).WithMessage("La hora de entrega debe ser futura.");
    }
}

public class SetDraftOrderDeliveryTimeHandler : IRequestHandler<SetDraftOrderDeliveryTimeCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public SetDraftOrderDeliveryTimeHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(SetDraftOrderDeliveryTimeCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        draft.SetDesiredDeliveryTime(request.UtcTime);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}