using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.SaleReturns;

public class SaleReturnItemDto
{
    public int Id { get; set; }

    public int SaleItemId { get; set; }

    public int SaleItemAllocationId { get; set; }

    public int StockLotId { get; set; }

    public int PurchaseId { get; set; }

    public required string PurchaseNumber { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public decimal Quantity { get; set; }

    public decimal UnitPurchasePrice { get; set; }

    public decimal UnitSalePrice { get; set; }

    public decimal LineRefundAmount { get; set; }

    public decimal LineCostReturned { get; set; }

    public decimal LineProfitReversed { get; set; }

    public string? Description { get; set; }
}
