using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Security;

namespace RestoAdmin.Application.Features.TenantRequests;

public record GetTenantRequestsQuery : IRequest<List<TenantRequestResponse>>;

public record TenantRequestResponse(
    Guid Id,
    DateTime CreatedAtUtc,
    string RestaurantName,
    string ContactName,
    string Email,
    string Phone,
    string? Message,
    string Status,
    DateTime? ReviewedAtUtc,
    Guid? TenantId,
    string? RejectionReason
);

public class GetTenantRequestsQueryHandler : IRequestHandler<GetTenantRequestsQuery, List<TenantRequestResponse>>
{
    private readonly ITenantRequestRepository _requests;
    private readonly PlatformOwnerGuard _ownerGuard;

    public GetTenantRequestsQueryHandler(ITenantRequestRepository requests, PlatformOwnerGuard ownerGuard)
    {
        _requests = requests;
        _ownerGuard = ownerGuard;
    }

    public async Task<List<TenantRequestResponse>> Handle(GetTenantRequestsQuery request, CancellationToken cancellationToken)
    {
        await _ownerGuard.EnsureOwnerAsync(cancellationToken);

        var rows = await _requests.GetAllAsync(cancellationToken);

        return rows.Select(r => new TenantRequestResponse(
            r.Id,
            r.CreatedAtUtc,
            r.RestaurantName,
            r.ContactName,
            r.Email,
            r.Phone,
            r.Message,
            r.Status.ToString(),
            r.ReviewedAtUtc,
            r.TenantId,
            r.RejectionReason
        )).ToList();
    }
}
