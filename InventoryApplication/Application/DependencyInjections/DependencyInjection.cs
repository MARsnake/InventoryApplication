using FluentValidation;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Companies;
using InventoryApplication.Application.Interfaces.Customers;
using InventoryApplication.Application.Interfaces.Dashboard;
using InventoryApplication.Application.Interfaces.Inventory;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.Purchases;
using InventoryApplication.Application.Interfaces.SaleReturns;
using InventoryApplication.Application.Interfaces.Sales;
using InventoryApplication.Application.Interfaces.SubCategories;
using InventoryApplication.Application.Interfaces.Suppliers;
using InventoryApplication.Application.Services.Categories;
using InventoryApplication.Application.Services.Companies;
using InventoryApplication.Application.Services.Customers;
using InventoryApplication.Application.Services.Dashboard;
using InventoryApplication.Application.Services.Inventory;
using InventoryApplication.Application.Services.Products;
using InventoryApplication.Application.Services.Purchases;
using InventoryApplication.Application.Services.SaleReturns;
using InventoryApplication.Application.Services.Sales;
using InventoryApplication.Application.Services.SubCategories;
using InventoryApplication.Application.Services.Suppliers;
using InventoryApplication.Application.Validators.Products;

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
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<ISaleReturnService, SaleReturnService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
