using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Products;

public class UnitOptionDto
{
    public UnitType Value { get; set; }

    public required string Name { get; set; }
}
