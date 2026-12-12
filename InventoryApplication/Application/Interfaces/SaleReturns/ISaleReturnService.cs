using InventoryApplication.Application.DTOs.SaleReturns;

namespace InventoryApplication.Application.Interfaces.SaleReturns;

public interface ISaleReturnService
{
    Task<SaleReturnDto> CreateAsync(
        CreateSaleReturnDto dto,
        CancellationToken cancellationToken = default);

    Task<List<SaleReturnDto>> GetAllAsync(
        int? saleId = null,
        int? customerId = null,
        int? companyId = null,
        int? productId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    Task<SaleReturnDto?> GetByIdAsync(
        int saleReturnId,
        CancellationToken cancellationToken = default);
}
