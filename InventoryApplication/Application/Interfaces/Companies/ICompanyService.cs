using InventoryApplication.Application.DTOs.Companies;

namespace InventoryApplication.Application.Interfaces.Companies;

public interface ICompanyService
{
    Task<CompanyDto> CreateAsync(
        CreateCompanyDto dto,
        CancellationToken cancellationToken = default);

    Task<List<CompanyDto>> GetAllAsync(
        string? searchTerm = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<CompanyDto?> GetByIdAsync(
        int companyId,
        CancellationToken cancellationToken = default);

    Task<CompanyDto> UpdateAsync(
        UpdateCompanyDto dto,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(
        int companyId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int companyId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int companyId,
        CancellationToken cancellationToken = default);
}
