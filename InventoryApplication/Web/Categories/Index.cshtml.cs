using FluentValidation;
using InventoryApplication.Application.DTOs.Categories;
using InventoryApplication.Application.DTOs.SubCategories;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Application.Interfaces.SubCategories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventoryApplication.Pages.Categories;

public class IndexModel : PageModel
{
    private readonly ICategoryService _categoryService;
    private readonly ISubCategoryService _subCategoryService;

    public IndexModel(ICategoryService categoryService, ISubCategoryService subCategoryService)
    {
        _categoryService = categoryService;
        _subCategoryService = subCategoryService;
    }

    [BindProperty]
    public CreateCategoryDto NewCategory { get; set; } = new() { Name = string.Empty };

    [BindProperty]
    public CreateSubCategoryDto NewSubCategory { get; set; } = new() { Name = string.Empty };

    public List<CategoryDto> Categories { get; private set; } = [];
    public List<SubCategoryDto> SubCategories { get; private set; } = [];
    public List<SelectListItem> CategoryOptions { get; private set; } = [];

    public async Task OnGetAsync()
    {
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostCreateCategoryAsync()
    {
        try
        {
            var created = await _categoryService.CreateAsync(NewCategory);
            TempData["SuccessMessage"] = $"دسته‌بندی «{created.Name}» ثبت شد.";
            return RedirectToPage();
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = string.Join(" | ", ex.Errors.Select(e => e.ErrorMessage));
        }
        catch (BusinessRuleException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategoryAsync(int id)
    {
        try
        {
            await _categoryService.DeleteAsync(id);
            TempData["SuccessMessage"] = "دسته‌بندی حذف شد.";
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateSubCategoryAsync()
    {
        try
        {
            var created = await _subCategoryService.CreateAsync(NewSubCategory);
            TempData["SuccessMessage"] = $"زیردسته‌بندی «{created.Name}» ثبت شد.";
            return RedirectToPage();
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = string.Join(" | ", ex.Errors.Select(e => e.ErrorMessage));
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSubCategoryAsync(int id)
    {
        try
        {
            await _subCategoryService.DeleteAsync(id);
            TempData["SuccessMessage"] = "زیردسته‌بندی حذف شد.";
        }
        catch (Exception ex) when (ex is NotFoundException or BusinessRuleException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Categories = await _categoryService.GetAllAsync();
        SubCategories = await _subCategoryService.GetAllAsync();
        CategoryOptions = Categories
            .Where(c => c.IsActive)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToList();
    }
}
