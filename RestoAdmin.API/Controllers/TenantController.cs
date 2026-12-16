using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.Tenant;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class TenantController : ApiControllerBase
{
    /// <summary>Datos del restaurante actual (incluye trial y configuración del bot).</summary>
    [HttpGet("settings")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<TenantSettingsResponse>> GetSettings()
    {
        var settings = await Mediator.Send(new GetTenantSettingsQuery());
        return Ok(settings);
    }

    /// <summary>Instrucciones de pago y rango de entrega que usa el bot.</summary>
    [HttpPut("settings")]
    [Authorize(Roles = "Admin,Owner")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UpdateSettings(UpdateTenantSettingsCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }

    /// <summary>Perfil público del restaurante y datos que usa el bot.</summary>
    [HttpGet("profile")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<TenantProfileResponse>> GetProfile()
    {
        var profile = await Mediator.Send(new GetTenantProfileQuery());
        return Ok(profile);
    }

    /// <summary>Guardar el perfil (puede quedar incompleto mientras se llena).</summary>
    [HttpPut("profile")]
    [Authorize(Roles = "Admin,Owner")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UpdateProfile(UpdateTenantProfileCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }
}
