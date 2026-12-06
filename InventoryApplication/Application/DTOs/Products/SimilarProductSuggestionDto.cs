using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Products;

public class SimilarProductSuggestionDto
{
    public int Id { get; set; }

    public required string ProductName { get; set; }

    public required string Sku { get; set; }

    public decimal? SalePrice { get; set; }

    public UnitType Unit { get; set; }

    public string UnitDisplayName => Unit.GetName();

    public decimal Quantity { get; set; }

    public string? Description { get; set; }

    public int SubCategoryId { get; set; }

    public required string SubCategoryName { get; set; }

    public required string CategoryName { get; set; }

    public bool IsExactMatch { get; set; }
}
