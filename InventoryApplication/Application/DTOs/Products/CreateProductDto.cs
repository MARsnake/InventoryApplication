using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Products;

public class CreateProductDto
{
    public required string ProductName { get; set; }

    public string? Description { get; set; }

    public int SubCategoryId { get; set; }

    public UnitType Unit { get; set; } = UnitType.Piece;
}
