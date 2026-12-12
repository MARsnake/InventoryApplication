using InventoryApplication.Application.DTOs.Suppliers;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Suppliers;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierDto>>> GetAll(
        [FromQuery] string? searchTerm = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _supplierService.GetAllAsync(searchTerm, isActive, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplierDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierService.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", id);

        return Ok(supplier);
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create(
        [FromBody] CreateSupplierDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _supplierService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SupplierDto>> Update(
        int id,
        [FromBody] UpdateSupplierDto dto,
        CancellationToken cancellationToken = default)
    {
        dto.Id = id;
        var updated = await _supplierService.UpdateAsync(dto, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _supplierService.ActivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _supplierService.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _supplierService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
