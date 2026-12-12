using FluentValidation;
using InventoryApplication.Application.DTOs.Products;

namespace InventoryApplication.Application.Validators.Products;

public class CreateProductValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductValidator()
    {
        RuleFor(p => p.ProductName)
            .NotEmpty()
            .WithMessage("نام محصول اجباری است")
            .MaximumLength(200)
            .WithMessage("نام محصول حداکثر باید 200 کاراکتر باشد");

        RuleFor(p => p.Description)
            .MaximumLength(1000)
            .WithMessage("توضیحات حداکثر می‌تواند 1000 کاراکتر باشد");

        RuleFor(p => p.SubCategoryId)
            .GreaterThan(0)
            .WithMessage("انتخاب زیردسته‌بندی الزامی است");

        RuleFor(p => p.Unit)
            .NotNull()
            .WithMessage("انتخاب واحد اندازه‌گیری کالا الزامی است")
            .IsInEnum()
            .WithMessage("واحد اندازه‌گیری معتبر نیست");
    }
}
