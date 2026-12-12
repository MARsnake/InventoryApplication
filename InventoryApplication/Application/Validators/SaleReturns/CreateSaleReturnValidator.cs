using FluentValidation;
using InventoryApplication.Application.DTOs.SaleReturns;

namespace InventoryApplication.Application.Validators.SaleReturns;

public class CreateSaleReturnValidator : AbstractValidator<CreateSaleReturnDto>
{
    public CreateSaleReturnValidator()
    {
        RuleFor(r => r.SaleId)
            .GreaterThan(0)
            .WithMessage("شناسه فاکتور فروش الزامی است.");

        RuleFor(r => r.ReturnDate)
            .Must(date => date!.Value != default)
            .WithMessage("تاریخ ثبت مرجوعی معتبر نیست.")
            .When(r => r.ReturnDate.HasValue);

        RuleFor(r => r.Description)
            .NotEmpty()
            .WithMessage("ثبت علت مرجوعی فروش اجباری است.")
            .MaximumLength(1000)
            .WithMessage("توضیحات مرجوعی نباید بیشتر از 1000 کاراکتر باشد.");

        RuleFor(r => r.Items)
            .NotEmpty()
            .WithMessage("سند مرجوعی باید حداقل شامل یک ردیف کالا باشد.")
            .Must(items => items is not null && items.Select(i => i.SaleItemId).Distinct().Count() == items.Count)
            .WithMessage("یک ردیف فاکتور فروش نباید بیش از یک بار در یک سند مرجوعی تکرار شود.");

        RuleForEach(r => r.Items)
            .SetValidator(new CreateSaleReturnItemValidator());
    }
}
