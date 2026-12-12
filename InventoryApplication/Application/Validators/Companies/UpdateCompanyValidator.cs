using FluentValidation;
using InventoryApplication.Application.DTOs.Companies;

namespace InventoryApplication.Application.Validators.Companies;

public class UpdateCompanyValidator : AbstractValidator<UpdateCompanyDto>
{
    public UpdateCompanyValidator()
    {
        RuleFor(c => c.Id)
            .GreaterThan(0).WithMessage("شناسه شرکت معتبر نیست.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("نام شرکت الزامی است.")
            .MaximumLength(150).WithMessage("نام شرکت نباید بیشتر از 150 کاراکتر باشد.");

        RuleFor(c => c.PhoneNumber)
            .MaximumLength(20).WithMessage("شماره تماس نباید بیشتر از 20 کاراکتر باشد.");

        RuleFor(c => c.Email)
            .MaximumLength(150).WithMessage("ایمیل نباید بیشتر از 150 کاراکتر باشد.");

        RuleFor(c => c.Email)
            .EmailAddress().WithMessage("فرمت ایمیل معتبر نیست.")
            .When(c => !string.IsNullOrWhiteSpace(c.Email));

        RuleFor(c => c.Website)
            .MaximumLength(200).WithMessage("وب‌سایت نباید بیشتر از 200 کاراکتر باشد.");

        RuleFor(c => c.Address)
            .MaximumLength(500).WithMessage("آدرس نباید بیشتر از 500 کاراکتر باشد.");

        RuleFor(c => c.NationalId)
            .MaximumLength(20).WithMessage("شناسه ملی نباید بیشتر از 20 کاراکتر باشد.");

        RuleFor(c => c.EconomicCode)
            .MaximumLength(20).WithMessage("کد اقتصادی نباید بیشتر از 20 کاراکتر باشد.");

        RuleFor(c => c.RegistrationNumber)
            .MaximumLength(30).WithMessage("شماره ثبت نباید بیشتر از 30 کاراکتر باشد.");
    }
}
