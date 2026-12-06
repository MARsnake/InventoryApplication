using FluentValidation;
using InventoryApplication.Application.DTOs.Products;

namespace InventoryApplication.Application.Validators.Products;

public class UpdateProductSalePriceValidator : AbstractValidator<UpdateProductSalePriceDto>
{
    public UpdateProductSalePriceValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("شناسه محصول معتبر نیست");

        RuleFor(x => x.NewSalePrice)
            .GreaterThan(0)
            .WithMessage("قیمت فروش جدید باید بزرگ‌تر از صفر باشد");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات حداکثر می‌تواند 1000 کاراکتر باشد");
    }
}
