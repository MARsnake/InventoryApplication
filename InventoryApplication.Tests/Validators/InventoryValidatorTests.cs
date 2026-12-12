using InventoryApplication.Application.DTOs.Inventory;
using InventoryApplication.Application.Validators.Inventory;
using InventoryApplication.Domain.Enum;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class InventoryValidatorTests
{
    private readonly AdjustStockValidator _adjustStockValidator = new();
    private readonly UpdateProductSalePriceValidator _updatePriceValidator = new();

    [Fact]
    public void AdjustStock_ValidAdjustmentOutWithDescription_ShouldPass()
    {
        var dto = new AdjustStockDto
        {
            StockLotId = 1,
            MovementType = StockMovementType.AdjustmentOut,
            Quantity = 2,
            Description = "شکستگی در انبار"
        };

        var result = _adjustStockValidator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(StockMovementType.PurchaseIn)]
    [InlineData(StockMovementType.SaleOut)]
    [InlineData(StockMovementType.ReturnIn)]
    public void AdjustStock_NonAdjustmentMovementType_ShouldFail(StockMovementType invalidType)
    {
        var dto = new AdjustStockDto
        {
            StockLotId = 1,
            MovementType = invalidType,
            Quantity = 1,
            Description = "تست نوع نامعتبر"
        };

        var result = _adjustStockValidator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void AdjustStock_EmptyDescription_ShouldFail()
    {
        var dto = new AdjustStockDto
        {
            StockLotId = 1,
            MovementType = StockMovementType.AdjustmentIn,
            Quantity = 3,
            Description = "   "
        };

        var result = _adjustStockValidator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UpdateProductSalePrice_ValidSaleAndMarketPurchasePrice_ShouldPass()
    {
        var dto = new UpdateProductSalePriceDto
        {
            ProductId = 5,
            NewSuggestedSalePrice = 1950000m,
            NewMarketPurchasePrice = 1500000m,
            Description = "افزایش قیمت بر اساس استعلام جدید تأمین‌کننده"
        };

        var result = _updatePriceValidator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateProductSalePrice_NegativeMarketPurchasePrice_ShouldFail()
    {
        var dto = new UpdateProductSalePriceDto
        {
            ProductId = 5,
            NewSuggestedSalePrice = 1950000m,
            NewMarketPurchasePrice = -100m
        };

        var result = _updatePriceValidator.Validate(dto);

        Assert.False(result.IsValid);
    }
}
