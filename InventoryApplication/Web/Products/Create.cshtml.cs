using FluentValidation;
using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.SubCategories;
using InventoryApplication.Domain.Enum;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventoryApplication.Pages.Products;

public class CreateModel : PageModel
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly ISubCategoryService _subCategoryService;

    public CreateModel(
        IProductService productService,
        ICategoryService categoryService,
        ISubCategoryService subCategoryService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _subCategoryService = subCategoryService;
    }

    [BindProperty]
    public CreateProductDto Input { get; set; } = new()
    {
        ProductName = string.Empty,
        Unit = UnitType.Piece
    };

    [BindProperty]
    public int? SelectedCategoryId { get; set; }

    public List<SelectListItem> UnitOptions { get; private set; } = [];
    public List<SelectListItem> CategoryOptions { get; private set; } = [];
    public List<SubCategoryOption> SubCategoryOptions { get; private set; } = [];

    public async Task OnGetAsync()
    {
        await LoadDropdownsAsync();
    }

    public async Task<IActionResult> OnGetSimilarProductsAsync(
        int subCategoryId,
        string? term,
        CancellationToken cancellationToken)
    {
        var suggestions = await _productService.SearchSimilarProductsAsync(
            subCategoryId,
            term,
            maxResults: 10,
            cancellationToken);

        return new JsonResult(suggestions);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadDropdownsAsync();

        try
        {
            var created = await _productService.CreateAsync(Input);

            TempData["SuccessMessage"] =
                $"محصول «{created.ProductName}» با کد «{created.Sku}» و واحد «{created.UnitDisplayName}» با موفقیت ثبت شد.";

            return RedirectToPage("/Products/Index");
        }
        catch (ValidationException ex)
        {
            foreach (var error in ex.Errors)
            {
                ModelState.AddModelError($"Input.{error.PropertyName}", error.ErrorMessage);
            }

            return Page();
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (NotFoundException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    private async Task LoadDropdownsAsync()
    {
        UnitOptions = _productService.GetUnitOptions()
            .Select(u => new SelectListItem
            {
                Value = u.Value.ToString(),
                Text = u.Name
            })
            .ToList();

        var categories = await _categoryService.GetAllAsync();
        CategoryOptions = categories
            .Where(c => c.IsActive)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            })
            .ToList();

        var subCategories = await _subCategoryService.GetAllAsync();
        SubCategoryOptions = subCategories
            .Where(s => s.IsActive)
            .Select(s => new SubCategoryOption(s.Id, s.Category.Id, s.Name))
            .ToList();
    }

    public record SubCategoryOption(int Id, int CategoryId, string Name);
}
