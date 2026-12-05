using InventoryApplication.Application.DTOs.Categories;

namespace InventoryApplication.Application.Interfaces.Categories;

public interface ICategoryService
{
    Task<CategoryDto> CreateAsync(CreateCategoryDto dto);

    Task<List<CategoryDto>> GetAllAsync(bool? isActive = null);

    Task<CategoryDto?> GetByIdAsync(int categoryId);

    Task<CategoryDto> UpdateAsync(UpdateCategoryDto dto);

    Task ActivateAsync(int categoryId);

    Task DeactivateAsync(int categoryId);

    Task DeleteAsync(int categoryId);
}
