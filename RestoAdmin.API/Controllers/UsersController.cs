using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.User;

namespace RestoAdmin.API.Controllers;

[Authorize(Roles = "Admin,Owner")]
public class UsersController : ApiControllerBase
{
    [HttpPost]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<Guid>> Create(CreateUserCommand command)
    {
        var userId = await Mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = userId }, userId);
    }

    /// <summary>
    /// Invita a una persona: se crea una invitación y se le envía un correo.
    /// La cuenta NO se crea hasta que ella ponga su propia contraseña.
    /// </summary>
    [HttpPost("invitations")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult> Invite(CreateInvitationCommand command)
    {
        var invitationId = await Mediator.Send(command);
        return Ok(new { invitationId });
    }

    [HttpGet]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<List<UserResponse>>> GetAll()
    {
        var users = await Mediator.Send(new GetAllUsersQuery());
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
    {
        var user = await Mediator.Send(new GetUserByIdQuery(id));
        return Ok(user);
    }

    [HttpPut("{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Update(Guid id, UpdateUserCommand command)
    {
        if (id != command.Id)
            return BadRequest("ID mismatch");

        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPut("{id:guid}/role")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UpdateRole(Guid id, UpdateRoleCommand command)
    {
        if (id != command.UserId)
            return BadRequest("El ID de la ruta no coincide con el cuerpo de la solicitud.");

        await Mediator.Send(command);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteUserCommand(id));
        return NoContent();
    }
}