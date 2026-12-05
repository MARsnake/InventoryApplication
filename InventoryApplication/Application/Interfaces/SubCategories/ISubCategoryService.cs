using InventoryApplication.Application.DTOs.SubCategories;

namespace InventoryApplication.Application.Interfaces.SubCategories;

public interface ISubCategoryService
{
    Task<SubCategoryDto> CreateAsync(CreateSubCategoryDto dto);

    Task<List<SubCategoryDto>> GetAllAsync(int? categoryId = null, bool? isActive = null);

    Task<SubCategoryDto?> GetByIdAsync(int subCategoryId);

    Task<SubCategoryDto> UpdateAsync(UpdateSubCategoryDto dto);

    Task ActivateAsync(int subCategoryId);

    Task DeactivateAsync(int subCategoryId);

    Task DeleteAsync(int subCategoryId);
}
