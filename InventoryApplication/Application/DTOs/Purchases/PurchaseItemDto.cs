using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Purchases;

public class PurchaseItemDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public decimal Quantity { get; set; }

    public decimal UnitBasePrice { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal LineTotal { get; set; }

    public decimal SuggestedSalePrice { get; set; }

    public bool IsGift { get; set; }

    public int? StockLotId { get; set; }

    public string? Description { get; set; }
}
