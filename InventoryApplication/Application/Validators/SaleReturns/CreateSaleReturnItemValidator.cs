using FluentValidation;
using InventoryApplication.Application.DTOs.SaleReturns;

namespace InventoryApplication.Application.Validators.SaleReturns;

public class CreateSaleReturnItemValidator : AbstractValidator<CreateSaleReturnItemDto>
{
    public CreateSaleReturnItemValidator()
    {
        RuleFor(x => x.SaleItemId)
            .GreaterThan(0)
            .WithMessage("انتخاب ردیف فاکتور فروش الزامی است.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("تعداد/مقدار مرجوعی باید بزرگ‌تر از صفر باشد.");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات ردیف مرجوعی نباید بیشتر از 1000 کاراکتر باشد.");
    }
}
