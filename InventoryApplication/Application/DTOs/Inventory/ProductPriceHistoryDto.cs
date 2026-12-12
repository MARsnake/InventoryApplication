namespace InventoryApplication.Application.DTOs.Inventory;

public class ProductPriceHistoryDto
{
    public int Id { get; set; }

    public int StockLotId { get; set; }

    public int ProductId { get; set; }

    public required string ProductName { get; set; }

    public required string ProductSku { get; set; }

    public int PurchaseId { get; set; }

    public required string PurchaseNumber { get; set; }

    public int SupplierId { get; set; }

    public required string SupplierName { get; set; }

    /// <summary>
    /// قیمت خرید خالص واقعی آن محموله در فاکتور خرید اولیه (قفل‌شده).
    /// </summary>
    public decimal InvoicePurchasePrice { get; set; }

    public decimal? OldPurchasePrice { get; set; }

    public decimal NewPurchasePrice { get; set; }

    public decimal? OldSalePrice { get; set; }

    public decimal NewSalePrice { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Description { get; set; }
}
