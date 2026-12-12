using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Inventory;

public class StockLotDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public int PurchaseId { get; set; }

    public int PurchaseItemId { get; set; }

    public required string PurchaseNumber { get; set; }

    public DateTime PurchaseDate { get; set; }

    public int SupplierId { get; set; }

    public required string SupplierName { get; set; }

    public decimal InitialQuantity { get; set; }

    public decimal RemainingQuantity { get; set; }

    public decimal UnitBasePrice { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// قیمت خرید خالص واقعی در فاکتور خرید (قفل‌شده و غیرقابل تغییر برای صحت حسابداری).
    /// </summary>
    public decimal PurchasePrice { get; set; }

    /// <summary>
    /// آخرین قیمت خرید روز / جایگزینی ثبت‌شده در ProductPriceHistory.
    /// </summary>
    public decimal LatestMarketPurchasePrice { get; set; }

    public decimal SuggestedSalePrice { get; set; }

    public bool IsGift { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
