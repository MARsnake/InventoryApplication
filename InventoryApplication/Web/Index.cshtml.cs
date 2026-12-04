using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.SubCategories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventoryApplication.Pages;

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

    public List<ProductDto> Products { get; private set; } = [];
    public List<SelectListItem> CategoryOptions { get; private set; } = [];
    public List<SubCategoryFilterItem> SubCategoryOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync();
        CategoryOptions = categories
            .Where(c => c.IsActive)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToList();

        var subCategories = await _subCategoryService.GetAllAsync();
        SubCategoryOptions = subCategories
            .Where(s => s.IsActive)
            .Select(s => new SubCategoryFilterItem(s.Id, s.Category.Id, s.Name))
            .ToList();

        Products = await _productService.SearchAsync(
            SearchTerm,
            CategoryId,
            SubCategoryId,
            isActive: true,
            cancellationToken);
    }

    public record SubCategoryFilterItem(int Id, int CategoryId, string Name);
}
