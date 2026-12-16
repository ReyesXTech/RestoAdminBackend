using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.Audit;

namespace RestoAdmin.API.Controllers;

/// <summary>
/// Auditoría de accesos. Solo el administrador del restaurante puede verla.
/// </summary>
[Authorize(Roles = "Admin,Owner")]
public class AuditController : ApiControllerBase
{
    [HttpGet("auth")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<List<AuthAuditLogResponse>>> GetAuthLog([FromQuery] int take = 100)
    {
        var logs = await Mediator.Send(new GetAuthAuditLogQuery(take));
        return Ok(logs);
    }
}
