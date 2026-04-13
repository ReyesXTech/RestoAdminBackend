using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderClientInfoCommand(
    Guid DraftOrderId,
    string FullName,
    string Phone
) : IRequest;

public class SetDraftOrderClientInfoValidator : AbstractValidator<SetDraftOrderClientInfoCommand>
{
    public SetDraftOrderClientInfoValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty();
    }
}

public class SetDraftOrderClientInfoHandler : IRequestHandler<SetDraftOrderClientInfoCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public SetDraftOrderClientInfoHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(SetDraftOrderClientInfoCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        var phone = PhoneNumber.Create(request.Phone);
        draft.SetClientInfo(request.FullName, phone);

        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}