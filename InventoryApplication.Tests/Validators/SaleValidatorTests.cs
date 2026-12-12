using InventoryApplication.Application.DTOs.Sales;
using InventoryApplication.Application.Validators.Sales;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class SaleValidatorTests
{
    private readonly CreateSaleValidator _validator = new();

    [Fact]
    public void CreateSale_WithExplicitActualSalePriceAndDefaultZeros_ShouldPass()
    {
        var dto = new CreateSaleDto
        {
            SaleDate = DateTime.UtcNow,
            CustomerId = 1,
            Items =
            [
                new CreateSaleItemDto
                {
                    ProductId = 5,
                    Quantity = 2,
                    ActualSalePrice = 92000m,
                    DiscountPercent = 0m,
                    DiscountAmount = 0m
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateSale_WithDiscountPercentOnly_ShouldPass()
    {
        var dto = new CreateSaleDto
        {
            SaleDate = DateTime.UtcNow,
            Items =
            [
                new CreateSaleItemDto
                {
                    ProductId = 5,
                    Quantity = 3,
                    DiscountPercent = 10m
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateSale_WithBothActualSalePriceAndDiscountPercent_ShouldFail()
    {
        var dto = new CreateSaleDto
        {
            SaleDate = DateTime.UtcNow,
            Items =
            [
                new CreateSaleItemDto
                {
                    ProductId = 5,
                    Quantity = 1,
                    ActualSalePrice = 90000m,
                    DiscountPercent = 10m
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateSale_WithEmptyItems_ShouldFail()
    {
        var dto = new CreateSaleDto
        {
            SaleDate = DateTime.UtcNow,
            Items = []
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }
}
