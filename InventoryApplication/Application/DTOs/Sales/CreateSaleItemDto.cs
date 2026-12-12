namespace InventoryApplication.Application.DTOs.Sales;

public class CreateSaleItemDto
{
    public int ProductId { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>
    /// قیمت فروش واقعی هر واحد (اختیاری).
    /// اگر کمتر از آخرین قیمت پیشنهادی سیستم وارد شود، مبلغ و درصد تخفیف به‌صورت خودکار محاسبه می‌شوند.
    /// اگر خالی بماند، بر اساس آخرین قیمت پیشنهادی و تخفیف (در صورت وجود) محاسبه می‌شود.
    /// </summary>
    public decimal? ActualSalePrice { get; set; }

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public string? Description { get; set; }
}
