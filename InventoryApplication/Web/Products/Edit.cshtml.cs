using FluentValidation;
using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Application.Interfaces.SubCategories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventoryApplication.Pages.Products;

public class EditModel : PageModel
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly ISubCategoryService _subCategoryService;

    public EditModel(
        IProductService productService,
        ICategoryService categoryService,
        ISubCategoryService subCategoryService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _subCategoryService = subCategoryService;
    }

    [BindProperty]
    public UpdateProductDto Input { get; set; } = new()
    {
        ProductName = string.Empty
    };

    [BindProperty]
    public int? SelectedCategoryId { get; set; }

    public string Sku { get; private set; } = string.Empty;
    public decimal CurrentQuantity { get; private set; }
    public List<SelectListItem> UnitOptions { get; private set; } = [];
    public List<SelectListItem> CategoryOptions { get; private set; } = [];
    public List<SubCategoryOption> SubCategoryOptions { get; private set; } = [];
    public List<ProductPriceHistoryDto> PriceHistory { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product is null)
            return NotFound();

        Input = new UpdateProductDto
        {
            Id = product.Id,
            ProductName = product.ProductName,
            Description = product.Description,
            SalePrice = product.SalePrice,
            SubCategoryId = product.SubCategoryId,
            Unit = product.Unit
        };

        SelectedCategoryId = product.CategoryId;
        Sku = product.Sku;
        CurrentQuantity = product.Quantity;

        await LoadPageExtrasAsync(id, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _productService.UpdateAsync(Input);
            TempData["SuccessMessage"] = $"محصول «{updated.ProductName}» با موفقیت ویرایش شد.";
            return RedirectToPage("/Products/Edit", new { id = updated.Id });
        }
        catch (ValidationException ex)
        {
            foreach (var error in ex.Errors)
            {
                ModelState.AddModelError($"Input.{error.PropertyName}", error.ErrorMessage);
            }
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (NotFoundException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        var existing = await _productService.GetByIdAsync(Input.Id);
        if (existing is not null)
        {
            Sku = existing.Sku;
            CurrentQuantity = existing.Quantity;
        }

        await LoadPageExtrasAsync(Input.Id, cancellationToken);
        return Page();
    }

    private async Task LoadPageExtrasAsync(int productId, CancellationToken cancellationToken)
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
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToList();

        var subCategories = await _subCategoryService.GetAllAsync();
        SubCategoryOptions = subCategories
            .Where(s => s.IsActive)
            .Select(s => new SubCategoryOption(s.Id, s.Category.Id, s.Name))
            .ToList();

        PriceHistory = await _productService.GetPriceHistoryAsync(productId, cancellationToken);
    }

    public record SubCategoryOption(int Id, int CategoryId, string Name);
}
