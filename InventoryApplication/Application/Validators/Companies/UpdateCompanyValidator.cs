using FluentValidation;
using InventoryApplication.Application.DTOs.Companies;

namespace InventoryApplication.Application.Validators.Companies;

public class UpdateCompanyValidator : AbstractValidator<UpdateCompanyDto>
{
    public UpdateCompanyValidator()
    {
        RuleFor(p => p.Name).NotEmpty().WithMessage("نام کمپانی نمیتواند خالی باشد").MaximumLength(50)
            .WithMessage("نام کمپانی نمیتواند بیشتر از 50 کرکتر باشد");
        RuleFor(p => p.Email).EmailAddress().MaximumLength(150).WithMessage("بیشتز از 150 کارکتر مجاز نیست");
        RuleFor(c => c.PhoneNumber).MaximumLength(14).WithMessage("نباید بیشتر از 14 رقم باشد");
    }
}