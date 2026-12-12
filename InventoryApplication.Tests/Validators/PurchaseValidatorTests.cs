using InventoryApplication.Application.DTOs.Purchases;
using InventoryApplication.Application.Validators.Purchases;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class PurchaseValidatorTests
{
    private readonly CreatePurchaseValidator _validator = new();

    [Fact]
    public void Validate_ValidRegularAndGiftItems_ShouldPass()
    {
        var dto = new CreatePurchaseDto
        {
            SupplierId = 1,
            PurchaseDate = DateTime.UtcNow,
            Items =
            [
                new CreatePurchaseItemDto
                {
                    ProductId = 10,
                    Quantity = 5,
                    UnitBasePrice = 65000m,
                    DiscountPercent = 4m,
                    SuggestedSalePrice = 80000m,
                    IsGift = false
                },
                new CreatePurchaseItemDto
                {
                    ProductId = 10,
                    Quantity = 1,
                    UnitBasePrice = 0m,
                    SuggestedSalePrice = null,
                    IsGift = true
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_BothDiscountPercentAndAmountProvided_ShouldFail()
    {
        var dto = new CreatePurchaseDto
        {
            SupplierId = 1,
            PurchaseDate = DateTime.UtcNow,
            Items =
            [
                new CreatePurchaseItemDto
                {
                    ProductId = 10,
                    Quantity = 2,
                    UnitBasePrice = 50000m,
                    DiscountPercent = 5m,
                    DiscountAmount = 2500m,
                    SuggestedSalePrice = 65000m,
                    IsGift = false
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_DiscountAmountExceedsUnitBasePrice_ShouldFail()
    {
        var dto = new CreatePurchaseDto
        {
            SupplierId = 1,
            PurchaseDate = DateTime.UtcNow,
            Items =
            [
                new CreatePurchaseItemDto
                {
                    ProductId = 10,
                    Quantity = 1,
                    UnitBasePrice = 50000m,
                    DiscountAmount = 60000m,
                    SuggestedSalePrice = 65000m,
                    IsGift = false
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_GiftItemWithPositiveBasePrice_ShouldFail()
    {
        var dto = new CreatePurchaseDto
        {
            SupplierId = 1,
            PurchaseDate = DateTime.UtcNow,
            Items =
            [
                new CreatePurchaseItemDto
                {
                    ProductId = 10,
                    Quantity = 1,
                    UnitBasePrice = 10000m,
                    IsGift = true
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyItems_ShouldFail()
    {
        var dto = new CreatePurchaseDto
        {
            SupplierId = 1,
            PurchaseDate = DateTime.UtcNow,
            Items = []
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }
}
