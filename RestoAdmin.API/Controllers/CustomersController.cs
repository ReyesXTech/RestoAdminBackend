using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.API.Attributes;
using RestoAdmin.Application.Features.Customer;
using System.Numerics;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class CustomersController : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateCustomerCommand command)
    {
        var customerId = await Mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = customerId }, customerId);
    }

    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<CustomerResponse>> GetById(Guid id)
    {
        var customer = await Mediator.Send(new GetCustomerByIdQuery(id));
        return Ok(customer);
    }

    [HttpGet("by-phone/{phone}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<CustomerResponse?>> GetByPhone(string phone)
    {
        var customer = await Mediator.Send(new GetCustomerByPhoneQuery(phone));
        return Ok(customer);
    }

    [HttpGet]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll()
    {
        var customers = await Mediator.Send(new GetAllCustomersQuery());
        return Ok(customers);
    }

    [HttpPut("by-phone/{phone}")]
    public async Task<IActionResult> Update(string phone, [FromBody] UpdateCustomerBody body)
    {
        var command = new UpdateCustomerCommand(
            body.FullName,
            phone,           // ← el teléfono viene solo de la ruta
            body.Address
        );
        await Mediator.Send(command);
        return NoContent();
    }
}