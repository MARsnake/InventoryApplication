using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Validators.Products;
using InventoryApplication.Domain.Enum;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class ProductValidatorTests
{
    private readonly CreateProductValidator _createValidator = new();

    [Fact]
    public void CreateProduct_MissingUnit_ShouldFail()
    {
        var dto = new CreateProductDto
        {
            ProductName = "پیچ خودکار ۴ سانتی",
            SubCategoryId = 1,
            Unit = null
        };

        var result = _createValidator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductDto.Unit));
    }

    [Fact]
    public void CreateProduct_ValidUnit_ShouldPass()
    {
        var dto = new CreateProductDto
        {
            ProductName = "پیچ خودکار ۴ سانتی",
            SubCategoryId = 1,
            Unit = UnitType.Piece
        };

        var result = _createValidator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateProduct_InvalidEnumUnit_ShouldFail()
    {
        var dto = new CreateProductDto
        {
            ProductName = "پیچ خودکار ۴ سانتی",
            SubCategoryId = 1,
            Unit = (UnitType)999
        };

        var result = _createValidator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductDto.Unit));
    }
}
