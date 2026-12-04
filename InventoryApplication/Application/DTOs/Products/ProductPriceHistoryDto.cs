namespace InventoryApplication.Application.DTOs.Products;

public class ProductPriceHistoryDto
{
    public int Id { get; set; }

    public decimal? OldSalePrice { get; set; }

    public decimal NewSalePrice { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Description { get; set; }
}
