using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Features.Product;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class ProductsController : ApiControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Guid>> Create(CreateProductCommand command)
    {
        var productId = await Mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = productId }, productId);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetById(Guid id)
    {
        var product = await Mediator.Send(new GetProductByIdQuery(id));
        return Ok(product);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductResponse>>> GetScroll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? searchTerm = null,
        [FromQuery] ProductCategory? category = null,
        [FromQuery] bool? isActive = null)
    {
        var query = new GetProductsScrollQuery(page, pageSize, searchTerm, category, isActive);
        var result = await Mediator.Send(query);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, UpdateProductCommand command)
    {
        if (id != command.Id)
            return BadRequest("ID mismatch");

        await Mediator.Send(command);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteProductCommand(id));
        return NoContent();
    }
}