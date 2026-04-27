using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Features.Auth;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace RestoAdmin.API.Controllers;


public class AuthController : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginCommand command)
    {
        var result = await Mediator.Send(command);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] // Requiere JWT válido (aunque esté a punto de ser revocado)
    public async Task<IActionResult> Logout()
    {
        var authHeader = HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            return BadRequest("Token no proporcionado.");

        var token = authHeader.Substring("Bearer ".Length).Trim();

        // Obtener la fecha de expiración del token (desde los claims)
        var expClaim = User.FindFirst("exp")?.Value;
        if (expClaim == null)
            return BadRequest("Token inválido o sin fecha de expiración.");

        var expUnix = long.Parse(expClaim);
        var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;

        // Revocar el token
        var repo = HttpContext.RequestServices.GetRequiredService<ITokenBlacklistRepository>();
        await repo.RevokeTokenAsync(token, expiresAtUtc);

        return NoContent();
    }

    #if DEBUG
    [HttpPost("seed")]
    [AllowAnonymous]
    public async Task<IActionResult> SeedAsync()
    {

        var command = new CreateUserCommand(
            FullName: "admin",
            Phone: "+5359497049",
            Role: UserRole.Admin,
            Password: "Admin123!"
            );

        try
        {
            var userId = await Mediator.Send(command);
            return Ok(new
            {
                message = "Usuario admin creado correctamente",
                userId,
                login = "admin",
                password = "Admin123!"
            });
        }
        catch (Exception ex) {

            return Ok(new
            {
                message = ex.Message,
                hint = "Puedes hacer login con : admin / Admin123! (si ya existían)"
            });
        }
    }
    #endif

}

