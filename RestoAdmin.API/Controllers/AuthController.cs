using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Login(LoginCommand command)
    {
        var result = await Mediator.Send(command);
        return Ok(result);
    }

    /// <summary>
    /// Solicita un enlace de recuperación. Responde siempre lo mismo (exista o no
    /// el email) para no revelar qué clientes hay registrados.
    /// </summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command)
    {
        await Mediator.Send(command);
        return Accepted(new { message = "Si el email existe, te hemos enviado un enlace para restablecer la contraseña." });
    }

    /// <summary>Consume el token del correo y cambia la contraseña.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }

    /// <summary>Acepta una invitación y crea la cuenta con la contraseña elegida.</summary>
    [HttpPost("accept-invitation")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> AcceptInvitation(AcceptInvitationCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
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

}

