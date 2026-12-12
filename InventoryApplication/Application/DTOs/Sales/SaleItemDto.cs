using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Sales;

public class SaleItemDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public decimal Quantity { get; set; }

    public decimal ReturnedQuantity { get; set; }

    public decimal RemainingReturnableQuantity => Quantity - ReturnedQuantity;

    public decimal SuggestedSalePrice { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal ActualSalePrice { get; set; }

    public decimal LineSuggestedTotal { get; set; }

    public decimal LineDiscountTotal { get; set; }

    public decimal LineNetTotal { get; set; }

    public decimal LineCostTotal { get; set; }

    public decimal LineProfit { get; set; }

    public string? Description { get; set; }

    public List<SaleItemAllocationDto> Allocations { get; set; } = [];
}
