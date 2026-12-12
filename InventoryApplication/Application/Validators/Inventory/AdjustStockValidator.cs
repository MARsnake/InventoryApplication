using FluentValidation;
using InventoryApplication.Application.DTOs.Inventory;
using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.Validators.Inventory;

public class AdjustStockValidator : AbstractValidator<AdjustStockDto>
{
    public AdjustStockValidator()
    {
        RuleFor(x => x.StockLotId)
            .GreaterThan(0)
            .WithMessage("انتخاب محموله انبار الزامی است.");

        RuleFor(x => x.MovementType)
            .Must(type => type is StockMovementType.AdjustmentIn or StockMovementType.AdjustmentOut)
            .WithMessage("نوع تعدیل موجودی فقط می‌تواند افزایش تعدیلی (AdjustmentIn) یا کاهش تعدیلی (AdjustmentOut) باشد.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("مقدار تعدیل موجودی باید بزرگ‌تر از صفر باشد.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("ثبت علت و توضیحات برای تعدیل دستی موجودی انبار اجباری است.")
            .MaximumLength(1000)
            .WithMessage("توضیحات تعدیل موجودی نباید بیشتر از 1000 کاراکتر باشد.");
    }
}
