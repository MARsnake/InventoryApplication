namespace InventoryApplication.Application.DTOs.Inventory;

public class UpdateProductSalePriceDto
{
    public int ProductId { get; set; }

    /// <summary>
    /// قیمت فروش پیشنهادی جدید که روی تمام محموله‌های دارای موجودی این کالا اعمال می‌شود.
    /// </summary>
    public decimal NewSuggestedSalePrice { get; set; }

    /// <summary>
    /// قیمت خرید روز / استعلامی جدید از تأمین‌کننده (اختیاری).
    /// در صورت ارسال، بدون تغییر قیمت خرید قفل‌شده فاکتور روی StockLot، در ProductPriceHistory ثبت می‌شود.
    /// </summary>
    public decimal? NewMarketPurchasePrice { get; set; }

    public string? Description { get; set; }
}
