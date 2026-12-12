namespace InventoryApplication.Application.DTOs.SaleReturns;

public class CreateSaleReturnItemDto
{
    /// <summary>
    /// شناسه ردیف فاکتور فروش (SaleItemId)؛ سیستم به‌صورت خودکار به ترتیب معکوس FIFO به تخصیص‌ها و محموله‌های اصلی برمی‌گرداند.
    /// </summary>
    public int SaleItemId { get; set; }

    public decimal Quantity { get; set; }

    public string? Description { get; set; }
}
