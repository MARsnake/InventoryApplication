using InventoryApplication.Application.DTOs.Sales;

namespace InventoryApplication.Application.Interfaces.Sales;

public interface ISaleService
{
    Task<SaleDto> CreateAsync(
        CreateSaleDto dto,
        CancellationToken cancellationToken = default);

    Task<List<SaleDto>> GetAllAsync(
        int? customerId = null,
        int? companyId = null,
        int? productId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    Task<SaleDto?> GetByIdAsync(
        int saleId,
        CancellationToken cancellationToken = default);
}
