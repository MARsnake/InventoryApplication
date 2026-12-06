using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Products;

public class ProductDto
{
    public int Id { get; set; }

    public required string ProductName { get; set; }

    public required string Sku { get; set; }

    public string? Description { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // اطلاعات زیردسته‌بندی و دسته‌بندی والد
    public int SubCategoryId { get; set; }

    public required string SubCategoryName { get; set; }

    public int CategoryId { get; set; }

    public required string CategoryName { get; set; }

    // موجودی کل فعلی در انبار (مجموع RemainingQuantity محموله‌های این کالا؛ قبل از اولین خرید برابر 0 است)
    public decimal TotalQuantity { get; set; }

    // تفکیک دقیق محموله‌ها، تأمین‌کنندگان و قیمت خرید/فروش هر محموله (قبل از اولین خرید خالی است)
    public List<ProductStockLotSummaryDto> StockLots { get; set; } = [];
}
