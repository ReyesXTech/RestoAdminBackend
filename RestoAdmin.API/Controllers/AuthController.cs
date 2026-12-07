using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RestoAdmin.API.Auth;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Application.Features.Auth;
using System.Security.Claims;

namespace RestoAdmin.API.Controllers;

public class AuthController : ApiControllerBase
{
    /// <summary>
    /// Inicia sesión. El JWT y el refresh token viajan en cookies httpOnly:
    /// el cuerpo solo devuelve los datos públicos del usuario.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginCommand command)
    {
        var result = await Mediator.Send(command);
        AuthCookies.Set(Response, result, Request.IsHttps);

        return Ok(new { result.UserId, result.FullName, result.Role, result.Email, result.IsPlatformOwner });
    }

    /// <summary>Renueva la sesión con el refresh token rotativo.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh()
    {
        var raw = Request.Cookies[AuthCookies.Refresh];
        if (string.IsNullOrWhiteSpace(raw))
            return Unauthorized();

        try
        {
            var result = await Mediator.Send(new RefreshSessionCommand(raw));
            AuthCookies.Set(Response, result, Request.IsHttps);
            return Ok(new { result.UserId, result.FullName, result.Role, result.Email, result.IsPlatformOwner });
        }
        catch (ValidationException)
        {
            AuthCookies.Clear(Response);
            return Unauthorized();
        }
    }

    /// <summary>Devuelve el usuario de la sesión actual.</summary>
    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<MeResponse>> Me()
    {
        var me = await Mediator.Send(new GetMeQuery());
        return Ok(me);
    }

    /// <summary>Sesiones activas del usuario (refresh tokens), sin exponer el hash.</summary>
    [HttpGet("sessions")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> GetSessions()
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var repo = HttpContext.RequestServices.GetRequiredService<IRefreshTokenRepository>();
        var sessions = await repo.GetActiveForUserAsync(userId.Value);

        var currentRaw = Request.Cookies[AuthCookies.Refresh];
        var currentHash = string.IsNullOrWhiteSpace(currentRaw) ? null : SecureToken.Hash(currentRaw);

        return Ok(sessions.Select(s => new
        {
            s.Id,
            s.CreatedAtUtc,
            s.ExpiresAtUtc,
            s.CreatedByIp,
            IsCurrent = currentHash is not null && s.TokenHash == currentHash
        }));
    }

    /// <summary>Revoca una sesión propia (por ejemplo, un dispositivo perdido).</summary>
    [HttpDelete("sessions/{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> RevokeSession(Guid id)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var repo = HttpContext.RequestServices.GetRequiredService<IRefreshTokenRepository>();
        var session = await repo.GetByIdAsync(id);

        if (session is null || session.UserId != userId.Value)
            return NotFound();

        if (session.IsActive)
        {
            session.Revoke();
            await repo.SaveChangesAsync();
        }

        return NoContent();
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Logout()
    {
        // El token de acceso puede venir de la cookie httpOnly (dashboard) o del
        // header (clientes técnicos). Se revoca en la lista negra si es válido.
        var accessToken = Request.Cookies[AuthCookies.Access];
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            var header = Request.Headers.Authorization.ToString();
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                accessToken = header["Bearer ".Length..].Trim();
        }

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            var expClaim = User.FindFirst("exp")?.Value;
            if (expClaim is not null && long.TryParse(expClaim, out var expUnix))
            {
                var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
                var repo = HttpContext.RequestServices.GetRequiredService<ITokenBlacklistRepository>();
                await repo.RevokeTokenAsync(accessToken, expiresAtUtc);
            }
        }

        await Mediator.Send(new LogoutCommand(Request.Cookies[AuthCookies.Refresh]));
        AuthCookies.Clear(Response);

        return NoContent();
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
}
