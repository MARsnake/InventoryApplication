using FluentValidation;
using InventoryApplication.Application.DTOs.Sales;

namespace InventoryApplication.Application.Validators.Sales;

public class CreateSaleValidator : AbstractValidator<CreateSaleDto>
{
    public CreateSaleValidator()
    {
        RuleFor(s => s.SaleDate)
            .NotEmpty()
            .WithMessage("تاریخ فاکتور فروش الزامی است.");

        RuleFor(s => s.CustomerId)
            .GreaterThan(0)
            .WithMessage("شناسه مشتری معتبر نیست.")
            .When(s => s.CustomerId.HasValue);

        RuleFor(s => s.CompanyId)
            .GreaterThan(0)
            .WithMessage("شناسه شرکت معتبر نیست.")
            .When(s => s.CompanyId.HasValue);

        RuleFor(s => s.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات فاکتور فروش نباید بیشتر از 1000 کاراکتر باشد.");

        RuleFor(s => s.Items)
            .NotEmpty()
            .WithMessage("فاکتور فروش باید حداقل شامل یک ردیف کالا باشد.");

        RuleForEach(s => s.Items)
            .SetValidator(new CreateSaleItemValidator());
    }
}
