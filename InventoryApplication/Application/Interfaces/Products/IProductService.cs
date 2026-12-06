using InventoryApplication.Application.DTOs.Products;

namespace InventoryApplication.Application.Interfaces.Products;

public interface IProductService
{
    Task<ProductDto> CreateAsync(CreateProductDto dto);

    Task<List<ProductDto>> GetAllAsync(bool? isActive = null);

    Task<ProductDto?> GetByIdAsync(int productId);

    Task<ProductDto> UpdateAsync(UpdateProductDto dto);

    Task<ProductDto> UpdateSalePriceAsync(UpdateProductSalePriceDto dto);

    Task DeactivateAsync(int productId);

    Task ActivateAsync(int productId);

    Task DeleteAsync(int productId);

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

    Task<List<ProductPriceHistoryDto>> GetPriceHistoryAsync(
        int productId,
        CancellationToken cancellationToken = default);
}
