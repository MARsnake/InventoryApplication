using FluentValidation;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.SubCategories;
using InventoryApplication.Application.Services.Categories;
using InventoryApplication.Application.Services.Products;
using InventoryApplication.Application.Services.SubCategories;
using InventoryApplication.Application.Validators.Products;
using InventoryApplication.Infrastructure.Data.Backfills;

namespace InventoryApplication.Application.DependencyInjections;

// فقط چون یک Validator را به عنوان Marker معرفی می‌کنیم، مابقی Validatorهای Assembly به‌صورت خودکار ثبت می‌شوند.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateProductValidator>();

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ISubCategoryService, SubCategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ProductNormalizedNameBackfillService>();

        return services;
    }
}
