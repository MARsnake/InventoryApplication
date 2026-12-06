namespace InventoryApplication.Application.DTOs.Products;

public class UpdateProductSalePriceDto
{
    public int ProductId { get; set; }

    public decimal NewSalePrice { get; set; }

    public string? Description { get; set; }
}
