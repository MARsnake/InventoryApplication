using InventoryApplication.Application.DTOs.Purchases;
using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.Interfaces.Purchases;

public interface IPurchaseService
{
    Task<PurchaseDto> CreateAsync(
        CreatePurchaseDto dto,
        CancellationToken cancellationToken = default);

    Task<List<PurchaseDto>> GetAllAsync(
        int? supplierId = null,
        PurchaseStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    Task<PurchaseDto?> GetByIdAsync(
        int purchaseId,
        CancellationToken cancellationToken = default);

    Task<PurchaseDto> UpdateAsync(
        UpdatePurchaseDto dto,
        CancellationToken cancellationToken = default);

    Task<PurchaseDto> ApproveAsync(
        int purchaseId,
        CancellationToken cancellationToken = default);

    Task<PurchaseDto> RejectAsync(
        int purchaseId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int purchaseId,
        CancellationToken cancellationToken = default);
}
