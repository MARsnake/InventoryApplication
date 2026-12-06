using InventoryApplication.Application.DTOs.Products;

namespace InventoryApplication.Application.Interfaces.Products;

public interface IProductService
{
    Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default);

    Task<List<ProductDto>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default);

    Task<ProductDto?> GetByIdAsync(int productId, CancellationToken cancellationToken = default);

    Task<ProductDto> UpdateAsync(UpdateProductDto dto, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int productId, CancellationToken cancellationToken = default);

    Task ActivateAsync(int productId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int productId, CancellationToken cancellationToken = default);

    List<UnitOptionDto> GetUnitOptions();

    Task<List<SimilarProductSuggestionDto>> SearchSimilarProductsAsync(
        int subCategoryId,
        string? searchTerm,
        int maxResults = 10,
        CancellationToken cancellationToken = default);

    Task<List<ProductDto>> SearchAsync(
        string? searchTerm = null,
        int? categoryId = null,
        int? subCategoryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
}
