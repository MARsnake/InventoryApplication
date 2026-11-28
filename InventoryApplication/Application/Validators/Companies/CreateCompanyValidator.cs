using FluentValidation;
using InventoryApplication.Application.DTOs.Companies;
namespace InventoryApplication.Application.Validators.Companies;

public class CreateCompanyValidator : AbstractValidator<CreateCompanyDto>
{
    public CreateCompanyValidator()
    {
        RuleFor(c => c.Name).NotEmpty().WithMessage("نام کمپانی نباید خالی باشد").MaximumLength(150)
            .WithMessage("نام کمپانی بیشتر 150 کارکتر نباید باشد");
        RuleFor(c => c.Email).EmailAddress().MaximumLength(150).WithMessage("نباید بیشتر 150 کارکتر باشد");
        RuleFor(c => c.PhoneNumber).MaximumLength(14).WithMessage("نباید بیشتر از 14 رقم باشد");
        

    }
}