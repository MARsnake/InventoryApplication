using InventoryApplication.Application.DTOs.Sales;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Sales;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SaleDto>>> GetAll(
        [FromQuery] int? customerId = null,
        [FromQuery] int? companyId = null,
        [FromQuery] int? productId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var sales = await _saleService.GetAllAsync(
            customerId,
            companyId,
            productId,
            fromDate,
            toDate,
            searchTerm,
            cancellationToken);

        return Ok(sales);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SaleDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var sale = await _saleService.GetByIdAsync(id, cancellationToken);
        if (sale is null)
            throw new NotFoundException("فاکتور فروش", id);

        return Ok(sale);
    }

    [HttpPost]
    public async Task<ActionResult<SaleDto>> Create(
        [FromBody] CreateSaleDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _saleService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
