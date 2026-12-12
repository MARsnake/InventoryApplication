using InventoryApplication.Application.DTOs.Customers;

namespace InventoryApplication.Application.Interfaces.Customers;

public interface ICustomerService
{
    Task<CustomerDto> CreateAsync(
        CreateCustomerDto dto,
        CancellationToken cancellationToken = default);

    Task<List<CustomerDto>> GetAllAsync(
        int? companyId = null,
        bool? isActive = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    Task<CustomerDto?> GetByIdAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task<CustomerDto> UpdateAsync(
        UpdateCustomerDto dto,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int customerId,
        CancellationToken cancellationToken = default);
}
