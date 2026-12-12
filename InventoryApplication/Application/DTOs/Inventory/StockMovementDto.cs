using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Inventory;

public class StockMovementDto
{
    public int Id { get; set; }

    public int StockLotId { get; set; }

    public StockMovementType MovementType { get; set; }

    public string MovementTypeDisplayName => MovementType.GetName();

    public decimal Quantity { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Description { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public int PurchaseId { get; set; }

    public required string PurchaseNumber { get; set; }

    public int? PurchaseItemId { get; set; }

    public int? SaleItemAllocationId { get; set; }

    public int? SaleReturnItemId { get; set; }
}
