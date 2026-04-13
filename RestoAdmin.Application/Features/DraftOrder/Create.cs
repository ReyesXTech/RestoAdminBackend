using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.DraftOrder;

public record CreateDraftOrderCommand : IRequest<Guid>;

public class CreateDraftOrderCommandHandler : IRequestHandler<CreateDraftOrderCommand, Guid>
{
    private readonly IDraftOrderRepository _draftOrderRepository;

    public CreateDraftOrderCommandHandler(IDraftOrderRepository draftOrderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
    }

    public async Task<Guid> Handle(CreateDraftOrderCommand request, CancellationToken cancellationToken)
    {
        var draft = RestoAdmin.Domain.Entities.DraftOrder.CreateEmpty();
        return await _draftOrderRepository.CreateAsync(draft, cancellationToken);
    }
}
