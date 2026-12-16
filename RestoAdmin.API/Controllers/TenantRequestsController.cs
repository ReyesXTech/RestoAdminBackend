using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RestoAdmin.Application.Features.TenantRequests;

namespace RestoAdmin.API.Controllers;

/// <summary>
/// Solicitudes de alta. La web pública puede crear una (anónimo, con límite);
/// solo el propietario de la plataforma puede listarlas, aprobarlas o rechazarlas.
/// </summary>
[Route("api/tenant-requests")]
public class TenantRequestsController : ApiControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult> Submit(SubmitTenantRequestCommand command)
    {
        var id = await Mediator.Send(command);
        return Created($"/api/tenant-requests/{id}", new { id });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Owner")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<List<TenantRequestResponse>>> GetAll()
    {
        var requests = await Mediator.Send(new GetTenantRequestsQuery());
        return Ok(requests);
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Admin,Owner")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult> Approve(Guid id)
    {
        var tenantId = await Mediator.Send(new ApproveTenantRequestCommand(id));
        return Ok(new { tenantId });
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "Admin,Owner")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult> Reject(Guid id, [FromBody] RejectTenantRequestBody body)
    {
        await Mediator.Send(new RejectTenantRequestCommand(id, body.Reason));
        return NoContent();
    }

    public record RejectTenantRequestBody(string? Reason);
}
