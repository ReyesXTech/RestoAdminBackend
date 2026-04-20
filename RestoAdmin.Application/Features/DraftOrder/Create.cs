using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.DraftOrder;

public record CreateDraftOrderCommand(string Phone) : IRequest<Guid>;

public class CreateDraftOrderValidator : AbstractValidator<CreateDraftOrderCommand>
{
    public CreateDraftOrderValidator()
    {
        RuleFor(x => x.Phone).NotEmpty();
    }
}

public class CreateDraftOrderCommandHandler : IRequestHandler<CreateDraftOrderCommand, Guid>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public CreateDraftOrderCommandHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task<Guid> Handle(CreateDraftOrderCommand request, CancellationToken cancellationToken)
    {
        var phone = PhoneNumber.Create(request.Phone);
        var draft = Domain.Entities.DraftOrder.CreateWithPhone(phone);
        return await _draftOrderRepository.CreateAsync(draft, cancellationToken);
    }
}