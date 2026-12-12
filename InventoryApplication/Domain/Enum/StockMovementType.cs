namespace InventoryApplication.Domain.Enum;

public enum StockMovementType
{
    PurchaseIn = 1,
    SaleOut = 2,
    ReturnIn = 3,
    AdjustmentIn = 4,
    AdjustmentOut = 5
}

public static class StockMovementTypeInfo
{
    public static string GetName(this StockMovementType movementType) => movementType switch
    {
        StockMovementType.PurchaseIn => "ورود از خرید",
        StockMovementType.SaleOut => "خروج بابت فروش",
        StockMovementType.ReturnIn => "برگشت از فروش",
        StockMovementType.AdjustmentIn => "افزایش تعدیلی (انبارگردانی)",
        StockMovementType.AdjustmentOut => "کاهش تعدیلی (انبارگردانی/ضایعات)",
        _ => movementType.ToString()
    };
}
