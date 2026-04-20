using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record SetDraftOrderClientNameCommand(Guid DraftOrderId, string FullName) : IRequest;

public class SetDraftOrderClientNameValidator : AbstractValidator<SetDraftOrderClientNameCommand>
{
    public SetDraftOrderClientNameValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
    }
}

public class SetDraftOrderClientNameHandler : IRequestHandler<SetDraftOrderClientNameCommand>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public SetDraftOrderClientNameHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task Handle(SetDraftOrderClientNameCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        draft.SetClientName(request.FullName);
        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
    }
}