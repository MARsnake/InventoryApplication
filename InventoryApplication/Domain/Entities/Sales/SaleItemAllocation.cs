using InventoryApplication.Domain.Entities.Inventory;

namespace InventoryApplication.Domain.Entities.Sales;

public class SaleItemAllocation
{
    public int Id { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>
    /// قیمت خرید هر واحد از محموله (StockLot) در لحظه تخصیص (Snapshot برای محاسبه سود و تورم نقطه‌به‌نقطه).
    /// </summary>
    public decimal UnitPurchasePrice { get; set; }

    /// <summary>
    /// قیمت فروش واقعی هر واحد برای این تخصیص مشخص (Snapshot برای محاسبه سود و تورم نقطه‌به‌نقطه).
    /// </summary>
    public decimal UnitSalePrice { get; set; }

    // Foreign Keys
    public int SaleItemId { get; set; }
    public SaleItem SaleItem { get; set; } = null!;

    public int StockLotId { get; set; }
    public StockLot StockLot { get; set; } = null!;

    // Navigation Properties
    public ICollection<SaleReturnItem> SaleReturnItems { get; set; } = new List<SaleReturnItem>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
