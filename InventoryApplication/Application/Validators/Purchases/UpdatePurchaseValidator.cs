using FluentValidation;
using InventoryApplication.Application.DTOs.Purchases;

namespace InventoryApplication.Application.Validators.Purchases;

public class UpdatePurchaseValidator : AbstractValidator<UpdatePurchaseDto>
{
    public UpdatePurchaseValidator()
    {
        RuleFor(p => p.Id)
            .GreaterThan(0)
            .WithMessage("شناسه سند خرید معتبر نیست.");

        RuleFor(p => p.SupplierId)
            .GreaterThan(0)
            .WithMessage("انتخاب تأمین‌کننده اجباری است.");

        RuleFor(p => p.PurchaseDate)
            .NotEmpty()
            .WithMessage("تاریخ سند خرید اجباری است.");

        RuleFor(p => p.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات سند خرید نباید بیشتر از 1000 کاراکتر باشد.");

        RuleFor(p => p.Items)
            .NotEmpty()
            .WithMessage("سند خرید باید حداقل شامل یک ردیف کالا باشد.");

        RuleForEach(p => p.Items)
            .SetValidator(new CreatePurchaseItemValidator());
    }
}
