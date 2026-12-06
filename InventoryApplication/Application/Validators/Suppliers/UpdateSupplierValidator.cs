using FluentValidation;
using InventoryApplication.Application.DTOs.Suppliers;

namespace InventoryApplication.Application.Validators.Suppliers;

public class UpdateSupplierValidator : AbstractValidator<UpdateSupplierDto>
{
    public UpdateSupplierValidator()
    {
        RuleFor(s => s.Id)
            .GreaterThan(0).WithMessage("شناسه تأمین‌کننده معتبر نیست");

        RuleFor(s => s.Name)
            .NotEmpty().WithMessage("نام تأمین‌کننده اجباری است")
            .MaximumLength(150).WithMessage("نام تأمین‌کننده نباید بیشتر از 150 کاراکتر باشد");

        RuleFor(s => s.Phone)
            .MaximumLength(20).WithMessage("شماره تماس نباید بیشتر از 20 کاراکتر باشد");

        RuleFor(s => s.Address)
            .MaximumLength(500).WithMessage("آدرس نباید بیشتر از 500 کاراکتر باشد");

        RuleFor(s => s.Description)
            .MaximumLength(1000).WithMessage("توضیحات نباید بیشتر از 1000 کاراکتر باشد");
    }
}
