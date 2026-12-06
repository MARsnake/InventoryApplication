using InventoryApplication.Application.DTOs.Suppliers;

namespace InventoryApplication.Application.Interfaces.Suppliers;

public interface ISupplierService
{
    Task<SupplierDto> CreateAsync(CreateSupplierDto dto, CancellationToken cancellationToken = default);

    Task<List<SupplierDto>> GetAllAsync(
        string? searchTerm = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<SupplierDto?> GetByIdAsync(int supplierId, CancellationToken cancellationToken = default);

    Task<SupplierDto> UpdateAsync(UpdateSupplierDto dto, CancellationToken cancellationToken = default);

    Task ActivateAsync(int supplierId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int supplierId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int supplierId, CancellationToken cancellationToken = default);
}
