using InventoryApplication.Application.DTOs.Inventory;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Inventory;
using InventoryApplication.Domain.Enum;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet("lots")]
    public async Task<ActionResult<List<StockLotDto>>> GetStockLots(
        [FromQuery] int? productId = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] bool? onlyAvailable = null,
        [FromQuery] bool? isGift = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var lots = await _inventoryService.GetStockLotsAsync(
            productId,
            supplierId,
            onlyAvailable,
            isGift,
            searchTerm,
            cancellationToken);

        return Ok(lots);
    }

    [HttpGet("lots/{id:int}")]
    public async Task<ActionResult<StockLotDto>> GetStockLotById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var lot = await _inventoryService.GetStockLotByIdAsync(id, cancellationToken);
        if (lot is null)
            throw new NotFoundException("محموله انبار", id);

        return Ok(lot);
    }

    [HttpPatch("products/{productId:int}/sale-price")]
    public async Task<ActionResult<List<StockLotDto>>> UpdateProductSalePrice(
        int productId,
        [FromBody] UpdateProductSalePriceDto dto,
        CancellationToken cancellationToken = default)
    {
        dto.ProductId = productId;
        var updatedLots = await _inventoryService.UpdateProductSalePriceAsync(dto, cancellationToken);
        return Ok(updatedLots);
    }

    [HttpPost("adjustments")]
    public async Task<ActionResult<StockLotDto>> AdjustStock(
        [FromBody] AdjustStockDto dto,
        CancellationToken cancellationToken = default)
    {
        var updatedLot = await _inventoryService.AdjustStockAsync(dto, cancellationToken);
        return Ok(updatedLot);
    }

    [HttpGet("movements")]
    public async Task<ActionResult<List<StockMovementDto>>> GetMovements(
        [FromQuery] int? productId = null,
        [FromQuery] int? stockLotId = null,
        [FromQuery] StockMovementType? movementType = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var movements = await _inventoryService.GetStockMovementsAsync(
            productId,
            stockLotId,
            movementType,
            fromDate,
            toDate,
            cancellationToken);

        return Ok(movements);
    }

    [HttpGet("price-history")]
    public async Task<ActionResult<List<ProductPriceHistoryDto>>> GetPriceHistory(
        [FromQuery] int? productId = null,
        [FromQuery] int? stockLotId = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var history = await _inventoryService.GetPriceHistoryAsync(
            productId,
            stockLotId,
            supplierId,
            fromDate,
            toDate,
            cancellationToken);

        return Ok(history);
    }
}
