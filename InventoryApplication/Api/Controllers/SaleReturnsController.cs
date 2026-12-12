using InventoryApplication.Application.DTOs.SaleReturns;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.SaleReturns;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SaleReturnsController : ControllerBase
{
    private readonly ISaleReturnService _saleReturnService;

    public SaleReturnsController(ISaleReturnService saleReturnService)
    {
        _saleReturnService = saleReturnService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SaleReturnDto>>> GetAll(
        [FromQuery] int? saleId = null,
        [FromQuery] int? customerId = null,
        [FromQuery] int? companyId = null,
        [FromQuery] int? productId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var saleReturns = await _saleReturnService.GetAllAsync(
            saleId,
            customerId,
            companyId,
            productId,
            fromDate,
            toDate,
            searchTerm,
            cancellationToken);

        return Ok(saleReturns);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SaleReturnDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var saleReturn = await _saleReturnService.GetByIdAsync(id, cancellationToken);
        if (saleReturn is null)
            throw new NotFoundException("سند مرجوعی فروش", id);

        return Ok(saleReturn);
    }

    [HttpPost]
    public async Task<ActionResult<SaleReturnDto>> Create(
        [FromBody] CreateSaleReturnDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _saleReturnService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
