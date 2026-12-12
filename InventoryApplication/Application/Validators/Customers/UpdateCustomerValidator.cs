using FluentValidation;
using InventoryApplication.Application.DTOs.Customers;

namespace InventoryApplication.Application.Validators.Customers;

public class UpdateCustomerValidator : AbstractValidator<UpdateCustomerDto>
{
    public UpdateCustomerValidator()
    {
        RuleFor(c => c.Id)
            .GreaterThan(0).WithMessage("شناسه مشتری معتبر نیست.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("نام مشتری الزامی است.")
            .MaximumLength(150).WithMessage("نام مشتری نباید بیشتر از 150 کاراکتر باشد.");

        RuleFor(c => c.PhoneNumber)
            .NotEmpty().WithMessage("شماره تماس مشتری برای تفکیک مشتریان هم‌نام الزامی است.")
            .MaximumLength(20).WithMessage("شماره تماس نباید بیشتر از 20 کاراکتر باشد.");

        RuleFor(c => c.Email)
            .MaximumLength(150).WithMessage("ایمیل نباید بیشتر از 150 کاراکتر باشد.");

        RuleFor(c => c.Email)
            .EmailAddress().WithMessage("فرمت ایمیل معتبر نیست.")
            .When(c => !string.IsNullOrWhiteSpace(c.Email));

        RuleFor(c => c.Address)
            .MaximumLength(500).WithMessage("آدرس نباید بیشتر از 500 کاراکتر باشد.");

        RuleFor(c => c.CompanyId)
            .GreaterThan(0).WithMessage("شناسه شرکت معتبر نیست.")
            .When(c => c.CompanyId.HasValue);
    }
}
