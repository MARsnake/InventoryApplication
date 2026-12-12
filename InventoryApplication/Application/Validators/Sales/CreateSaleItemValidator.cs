using FluentValidation;
using InventoryApplication.Application.DTOs.Sales;

namespace InventoryApplication.Application.Validators.Sales;

public class CreateSaleItemValidator : AbstractValidator<CreateSaleItemDto>
{
    public CreateSaleItemValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("انتخاب کالا الزامی است.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("مقدار فروش کالا باید بزرگ‌تر از صفر باشد.");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات ردیف فروش نباید بیشتر از 1000 کاراکتر باشد.");

        RuleFor(x => x.ActualSalePrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("قیمت فروش واقعی نمی‌تواند منفی باشد.")
            .When(x => x.ActualSalePrice.HasValue);

        RuleFor(x => x.DiscountPercent)
            .InclusiveBetween(0, 100)
            .WithMessage("درصد تخفیف فروش باید بین 0 تا 100 باشد.")
            .When(x => x.DiscountPercent.HasValue);

        RuleFor(x => x.DiscountAmount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("مبلغ تخفیف فروش نمی‌تواند منفی باشد.")
            .When(x => x.DiscountAmount.HasValue);

        RuleFor(x => x)
            .Must(HaveAtMostOnePricingMode)
            .WithMessage("فقط یکی از موارد «قیمت فروش واقعی»، «درصد تخفیف» یا «مبلغ تخفیف» را وارد کنید تا بقیه به‌صورت خودکار محاسبه شوند.");
    }

    private static bool HaveAtMostOnePricingMode(CreateSaleItemDto item)
    {
        var modesCount = 0;
        if (item.ActualSalePrice.HasValue)
            modesCount++;
        if ((item.DiscountPercent ?? 0m) > 0m)
            modesCount++;
        if ((item.DiscountAmount ?? 0m) > 0m)
            modesCount++;

        return modesCount <= 1;
    }
}
