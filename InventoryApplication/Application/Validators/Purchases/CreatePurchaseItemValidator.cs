using FluentValidation;
using InventoryApplication.Application.DTOs.Purchases;

namespace InventoryApplication.Application.Validators.Purchases;

public class CreatePurchaseItemValidator : AbstractValidator<CreatePurchaseItemDto>
{
    public CreatePurchaseItemValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("انتخاب کالا اجباری است.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("تعداد/مقدار کالا باید بزرگ‌تر از صفر باشد.");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات ردیف خرید نباید بیشتر از 1000 کاراکتر باشد.");

        When(x => x.IsGift, () =>
        {
            RuleFor(x => x.UnitBasePrice)
                .Equal(0)
                .WithMessage("قیمت واحد پایه برای کالای اشانتیون باید صفر باشد.");

            RuleFor(x => x.DiscountPercent)
                .Equal(0)
                .WithMessage("کالای اشانتیون نمی‌تواند درصد تخفیف داشته باشد.")
                .When(x => x.DiscountPercent.HasValue);

            RuleFor(x => x.DiscountAmount)
                .Equal(0)
                .WithMessage("کالای اشانتیون نمی‌تواند مبلغ تخفیف داشته باشد.")
                .When(x => x.DiscountAmount.HasValue);

            RuleFor(x => x.SuggestedSalePrice)
                .GreaterThanOrEqualTo(0)
                .WithMessage("قیمت پیشنهادی فروش نمی‌تواند منفی باشد.")
                .When(x => x.SuggestedSalePrice.HasValue);
        });

        When(x => !x.IsGift, () =>
        {
            RuleFor(x => x.UnitBasePrice)
                .GreaterThan(0)
                .WithMessage("قیمت واحد پایه در خرید عادی باید بزرگ‌تر از صفر باشد.");

            RuleFor(x => x.SuggestedSalePrice)
                .NotNull()
                .WithMessage("قیمت پیشنهادی فروش در خرید عادی اجباری است.")
                .GreaterThanOrEqualTo(0)
                .WithMessage("قیمت پیشنهادی فروش نمی‌تواند منفی باشد.");

            RuleFor(x => x.DiscountPercent)
                .InclusiveBetween(0, 100)
                .WithMessage("درصد تخفیف باید بین 0 تا 100 باشد.")
                .When(x => x.DiscountPercent.HasValue);

            RuleFor(x => x.DiscountAmount)
                .GreaterThanOrEqualTo(0)
                .WithMessage("مبلغ تخفیف نمی‌تواند منفی باشد.")
                .LessThanOrEqualTo(x => x.UnitBasePrice)
                .WithMessage("مبلغ تخفیف هر واحد نمی‌تواند از قیمت پایه همان واحد بیشتر باشد.")
                .When(x => x.DiscountAmount.HasValue);

            RuleFor(x => x)
                .Must(x => !((x.DiscountPercent ?? 0) > 0 && (x.DiscountAmount ?? 0) > 0))
                .WithMessage("نمی‌توانید هم‌زمان هم درصد تخفیف و هم مبلغ تخفیف وارد کنید؛ فقط یکی را وارد کنید.");
        });
    }
}
