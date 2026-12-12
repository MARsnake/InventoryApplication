using InventoryApplication.Application.DTOs.Categories;

namespace InventoryApplication.Application.Interfaces.Categories;

public interface ICategoryService
{
    Task<CategoryDto> CreateAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default);

    Task<List<CategoryDto>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default);

    Task<CategoryDto?> GetByIdAsync(int categoryId, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateAsync(UpdateCategoryDto dto, CancellationToken cancellationToken = default);

    Task ActivateAsync(int categoryId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int categoryId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int categoryId, CancellationToken cancellationToken = default);
}
