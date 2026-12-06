namespace InventoryApplication.Application.DTOs.Purchases;

public class CreatePurchaseItemDto
{
    public int ProductId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitBasePrice { get; set; }

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public decimal? SuggestedSalePrice { get; set; }

    public bool IsGift { get; set; }

    public string? Description { get; set; }
}
