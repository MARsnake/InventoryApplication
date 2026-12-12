using InventoryApplication.Application.DTOs.Purchases;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Purchases;
using InventoryApplication.Domain.Enum;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchasesController : ControllerBase
{
    private readonly IPurchaseService _purchaseService;

    public PurchasesController(IPurchaseService purchaseService)
    {
        _purchaseService = purchaseService;
    }

    [HttpGet]
    public async Task<ActionResult<List<PurchaseDto>>> GetAll(
        [FromQuery] int? supplierId = null,
        [FromQuery] PurchaseStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var purchases = await _purchaseService.GetAllAsync(
            supplierId,
            status,
            fromDate,
            toDate,
            searchTerm,
            cancellationToken);

        return Ok(purchases);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _purchaseService.GetByIdAsync(id, cancellationToken);
        if (purchase is null)
            throw new NotFoundException("سند خرید", id);

        return Ok(purchase);
    }

    [HttpPost]
    public async Task<ActionResult<PurchaseDto>> Create(
        [FromBody] CreatePurchaseDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _purchaseService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PurchaseDto>> Update(
        int id,
        [FromBody] UpdatePurchaseDto dto,
        CancellationToken cancellationToken = default)
    {
        dto.Id = id;
        var updated = await _purchaseService.UpdateAsync(dto, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/approve")]
    public async Task<ActionResult<PurchaseDto>> Approve(
        int id,
        CancellationToken cancellationToken = default)
    {
        var approved = await _purchaseService.ApproveAsync(id, cancellationToken);
        return Ok(approved);
    }

    [HttpPatch("{id:int}/reject")]
    public async Task<ActionResult<PurchaseDto>> Reject(
        int id,
        CancellationToken cancellationToken = default)
    {
        var rejected = await _purchaseService.RejectAsync(id, cancellationToken);
        return Ok(rejected);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _purchaseService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
