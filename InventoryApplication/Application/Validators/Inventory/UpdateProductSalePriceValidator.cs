using FluentValidation;
using InventoryApplication.Application.DTOs.Inventory;

namespace InventoryApplication.Application.Validators.Inventory;

public class UpdateProductSalePriceValidator : AbstractValidator<UpdateProductSalePriceDto>
{
    public UpdateProductSalePriceValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("شناسه کالا معتبر نیست.");

        RuleFor(x => x.NewSuggestedSalePrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("قیمت فروش پیشنهادی جدید نمی‌تواند منفی باشد.");

        RuleFor(x => x.NewMarketPurchasePrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("قیمت خرید روز جدید نمی‌تواند منفی باشد.")
            .When(x => x.NewMarketPurchasePrice.HasValue);

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات تغییر قیمت نباید بیشتر از 1000 کاراکتر باشد.");
    }
}
