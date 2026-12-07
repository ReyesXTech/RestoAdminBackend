using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Application.Features.Audit;

public record GetAuthAuditLogQuery(int Take = 100) : IRequest<List<AuthAuditLogResponse>>;

public record AuthAuditLogResponse(
    Guid Id,
    DateTime CreatedAtUtc,
    string EventName,
    bool Success,
    string? Email,
    Guid? UserId,
    string? IpAddress,
    string? UserAgent
);

public class GetAuthAuditLogQueryHandler : IRequestHandler<GetAuthAuditLogQuery, List<AuthAuditLogResponse>>
{
    private readonly IAuthAuditLogRepository _audit;
    private readonly ITenantProvider _tenantProvider;

    public GetAuthAuditLogQueryHandler(IAuthAuditLogRepository audit, ITenantProvider tenantProvider)
    {
        _audit = audit;
        _tenantProvider = tenantProvider;
    }

    public async Task<List<AuthAuditLogResponse>> Handle(GetAuthAuditLogQuery request, CancellationToken cancellationToken)
    {
        // Solo el restaurante del usuario: un admin no ve los accesos de otro.
        var logs = await _audit.GetLatestAsync(_tenantProvider.TenantId, request.Take, cancellationToken);

        return logs.Select(l => new AuthAuditLogResponse(
            l.Id,
            l.CreatedAtUtc,
            l.EventName,
            l.Success,
            l.Email,
            l.UserId,
            l.IpAddress,
            l.UserAgent
        )).ToList();
    }
}
