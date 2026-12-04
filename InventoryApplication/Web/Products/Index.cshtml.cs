using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.SubCategories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventoryApplication.Pages.Products;

public class IndexModel : PageModel
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly ISubCategoryService _subCategoryService;

    public IndexModel(
        IProductService productService,
        ICategoryService categoryService,
        ISubCategoryService subCategoryService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _subCategoryService = subCategoryService;
    }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SubCategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsActive { get; set; }

    public List<ProductDto> Products { get; private set; } = [];
    public List<SelectListItem> CategoryOptions { get; private set; } = [];
    public List<SubCategoryFilterItem> SubCategoryOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadDataAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id)
    {
        try
        {
            await _productService.DeactivateAsync(id);
            TempData["SuccessMessage"] = "محصول غیرفعال شد.";
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostActivateAsync(int id)
    {
        try
        {
            await _productService.ActivateAsync(id);
            TempData["SuccessMessage"] = "محصول فعال شد.";
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        try
        {
            await _productService.DeleteAsync(id);
            TempData["SuccessMessage"] = "محصول با موفقیت حذف شد.";
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync();
        CategoryOptions = categories
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToList();

        var subCategories = await _subCategoryService.GetAllAsync();
        SubCategoryOptions = subCategories
            .Select(s => new SubCategoryFilterItem(s.Id, s.Category.Id, s.Name))
            .ToList();

        Products = await _productService.SearchAsync(
            SearchTerm,
            CategoryId,
            SubCategoryId,
            IsActive,
            cancellationToken);
    }

    public record SubCategoryFilterItem(int Id, int CategoryId, string Name);
}
