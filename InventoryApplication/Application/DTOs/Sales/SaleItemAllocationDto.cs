namespace InventoryApplication.Application.DTOs.Sales;

public class SaleItemAllocationDto
{
    public int Id { get; set; }

    public int StockLotId { get; set; }

    public int PurchaseId { get; set; }

    public required string PurchaseNumber { get; set; }

    public decimal Quantity { get; set; }

    public decimal ReturnedQuantity { get; set; }

    public decimal RemainingReturnableQuantity => Quantity - ReturnedQuantity;

    public decimal UnitPurchasePrice { get; set; }

    public decimal UnitSalePrice { get; set; }

    public decimal LineCostTotal { get; set; }

    public decimal LineRevenueTotal { get; set; }

    public decimal LineProfit { get; set; }
}
