namespace InventoryApplication.Application.DTOs.Products;

/// <summary>
/// خلاصه وضعیت هر محموله (StockLot) مربوط به یک محصول به تفکیک تأمین‌کننده و سند خرید.
/// </summary>
public class ProductStockLotSummaryDto
{
    public int StockLotId { get; set; }

    public int PurchaseId { get; set; }

    public required string PurchaseNumber { get; set; }

    public DateTime PurchaseDate { get; set; }

    public int SupplierId { get; set; }

    public required string SupplierName { get; set; }

    public decimal InitialQuantity { get; set; }

    public decimal RemainingQuantity { get; set; }

    public decimal UnitBasePrice { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal LatestMarketPurchasePrice { get; set; }

    public decimal SuggestedSalePrice { get; set; }

    public bool IsGift { get; set; }
}
