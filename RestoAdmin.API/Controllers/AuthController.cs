using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.Auth;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.API.Controllers;

[AllowAnonymous]
public class AuthController : ApiControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginCommand command)
    {
        var result = await Mediator.Send(command);
        return Ok(result);
    }

    #if DEBUG
        [HttpPost("seed")]
        [AllowAnonymous]
        public async Task<IActionResult> SeedAdmin()
        {
            var command = new CreateUserCommand(
                FullName: "admin",
                Phone: "+5355555555",
                Role: UserRole.Admin,
                Password: "321"
            );

            try
            {
                var userId = await Mediator.Send(command);
                return Ok($"Usuario admin creado con ID: {userId}. Usa FullName: 'admin' y Password: 'Admin123!' para login.");
            }
            catch (FluentValidation.ValidationException) // <-- Usamos el tipo completo
            {
                return Ok("El usuario admin ya existe. Puedes hacer login con FullName: 'admin' y Password: 'Admin123!'");
            }
            catch (Domain.Exceptions.DomainValidationException) // También por si acaso
            {
                return Ok("El usuario admin ya existe. Puedes hacer login con FullName: 'admin' y Password: 'Admin123!'");
            }
        }
    #endif
}