using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.API.Attributes;
using RestoAdmin.Application.Features.Customer;

namespace RestoAdmin.API.Controllers;

[Authorize] // Por defecto, requiere JWT para todo
public class CustomersController : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateCustomerCommand command)
    {
        var customerId = await Mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = customerId }, customerId);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [JwtOrApiKey] // JWT o API Key
    public async Task<ActionResult<CustomerResponse>> GetById(Guid id)
    {
        var customer = await Mediator.Send(new GetCustomerByIdQuery(id));
        return Ok(customer);
    }

    [HttpGet("by-phone/{phone}")]
    [AllowAnonymous]
    [JwtOrApiKey] // JWT o API Key
    public async Task<ActionResult<CustomerResponse?>> GetByPhone(string phone)
    {
        var customer = await Mediator.Send(new GetCustomerByPhoneQuery(phone));
        return Ok(customer);
    }

    [HttpGet]
    [AllowAnonymous]
    [JwtOrApiKey] // JWT o API Key
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll()
    {
        var customers = await Mediator.Send(new GetAllCustomersQuery());
        return Ok(customers);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerCommand command)
    {
        if (id != command.Id)
            return BadRequest("ID mismatch");

        await Mediator.Send(command);
        return NoContent();
    }
}