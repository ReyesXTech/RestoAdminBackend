using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.TenantRequests;

public record RejectTenantRequestCommand(Guid Id, string? Reason) : IRequest;

public class RejectTenantRequestCommandHandler : IRequestHandler<RejectTenantRequestCommand>
{
    private readonly ITenantRequestRepository _requests;
    private readonly PlatformOwnerGuard _ownerGuard;
    private readonly ICurrentUserService _currentUser;

    public RejectTenantRequestCommandHandler(
        ITenantRequestRepository requests,
        PlatformOwnerGuard ownerGuard,
        ICurrentUserService currentUser)
    {
        _requests = requests;
        _ownerGuard = ownerGuard;
        _currentUser = currentUser;
    }

    public async Task Handle(RejectTenantRequestCommand request, CancellationToken cancellationToken)
    {
        await _ownerGuard.EnsureOwnerAsync(cancellationToken);

        var userId = _currentUser.UserId
            ?? throw new ForbiddenException("No hay usuario autenticado.");

        var tenantRequest = await _requests.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantRequest), request.Id);

        tenantRequest.Reject(request.Reason, userId);

        await _requests.SaveChangesAsync(cancellationToken);
    }
}
