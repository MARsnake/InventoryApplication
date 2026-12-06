using InventoryApplication.Domain.Entities.Inventory;

namespace InventoryApplication.Domain.Entities.Products;

/// <summary>
/// تاریخچه ثبت و تغییرات قیمت خرید و قیمت فروش پیشنهادی به تفکیک هر محموله (StockLot).
/// محصول و تأمین‌کننده از مسیر StockLot -> PurchaseItem قابل دسترسی هستند.
/// </summary>
public class ProductPriceHistory
{
    public int Id { get; set; }
    public decimal? OldPurchasePrice { get; set; }
    public decimal NewPurchasePrice { get; set; }
    public decimal? OldSalePrice { get; set; }
    public decimal NewSalePrice { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }

    // Foreign Key به محموله ورودی انبار
    public int StockLotId { get; set; }
    public StockLot StockLot { get; set; } = null!;
}
