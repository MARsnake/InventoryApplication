using InventoryApplication.Application.DTOs.SubCategories;

namespace InventoryApplication.Application.Interfaces.SubCategories;

public interface ISubCategoryService
{
    Task<SubCategoryDto> CreateAsync(CreateSubCategoryDto dto, CancellationToken cancellationToken = default);

    Task<List<SubCategoryDto>> GetAllAsync(
        int? categoryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<SubCategoryDto?> GetByIdAsync(int subCategoryId, CancellationToken cancellationToken = default);

    Task<SubCategoryDto> UpdateAsync(UpdateSubCategoryDto dto, CancellationToken cancellationToken = default);

    Task ActivateAsync(int subCategoryId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int subCategoryId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int subCategoryId, CancellationToken cancellationToken = default);
}
