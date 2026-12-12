using InventoryApplication.Application.DTOs.SaleReturns;
using InventoryApplication.Application.Validators.SaleReturns;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class SaleReturnValidatorTests
{
    private readonly CreateSaleReturnValidator _validator = new();

    [Fact]
    public void CreateSaleReturn_ValidWithReason_ShouldPass()
    {
        var dto = new CreateSaleReturnDto
        {
            SaleId = 10,
            ReturnDate = DateTime.UtcNow,
            Description = "انصراف مشتری از خرید بخشی از اقلام",
            Items =
            [
                new CreateSaleReturnItemDto
                {
                    SaleItemId = 25,
                    Quantity = 2
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateSaleReturn_EmptyReason_ShouldFail()
    {
        var dto = new CreateSaleReturnDto
        {
            SaleId = 10,
            ReturnDate = DateTime.UtcNow,
            Description = "   ",
            Items =
            [
                new CreateSaleReturnItemDto
                {
                    SaleItemId = 25,
                    Quantity = 1
                }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateSaleReturn_DuplicateSaleItemId_ShouldFail()
    {
        var dto = new CreateSaleReturnDto
        {
            SaleId = 10,
            ReturnDate = DateTime.UtcNow,
            Description = "ایراد فنی کالا",
            Items =
            [
                new CreateSaleReturnItemDto { SaleItemId = 25, Quantity = 1 },
                new CreateSaleReturnItemDto { SaleItemId = 25, Quantity = 2 }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateSaleReturn_WithoutReturnDate_ShouldPass()
    {
        var dto = new CreateSaleReturnDto
        {
            SaleId = 10,
            ReturnDate = null,
            Description = "برگشت کالا بدون محدودیت زمانی",
            Items =
            [
                new CreateSaleReturnItemDto { SaleItemId = 25, Quantity = 1 }
            ]
        };

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }
}
