using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Companies;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Companies;
using InventoryApplication.Domain.Entities.CustomersAndCompanies;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.Companies;

public class CompanyService : ICompanyService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateCompanyDto> _createValidator;
    private readonly IValidator<UpdateCompanyDto> _updateValidator;

    public CompanyService(
        AppDbContext context,
        IValidator<CreateCompanyDto> createValidator,
        IValidator<UpdateCompanyDto> updateValidator)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<CompanyDto> CreateAsync(
        CreateCompanyDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.Name.Trim();
        var address = NormalizeOptional(dto.Address);
        var phoneNumber = NormalizeOptional(dto.PhoneNumber);
        var email = NormalizeOptional(dto.Email);
        var website = NormalizeOptional(dto.Website);
        var nationalId = NormalizeOptional(dto.NationalId);
        var economicCode = NormalizeOptional(dto.EconomicCode);
        var registrationNumber = NormalizeOptional(dto.RegistrationNumber);

        await EnsureUniqueFieldsAsync(
            excludeCompanyId: null,
            name: name,
            nationalId: nationalId,
            economicCode: economicCode,
            registrationNumber: registrationNumber,
            cancellationToken: cancellationToken);

        var company = new Company
        {
            Name = name,
            Address = address,
            PhoneNumber = phoneNumber,
            Email = email,
            Website = website,
            NationalId = nationalId,
            EconomicCode = economicCode,
            RegistrationNumber = registrationNumber,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Companies.Add(company);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("اطلاعات ثبتی شرکت (شناسه ملی یا کد اقتصادی) تکراری است.");
        }

        return (await GetByIdAsync(company.Id, cancellationToken))!;
    }

    public async Task<List<CompanyDto>> GetAllAsync(
        string? searchTerm = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Companies.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.Name, pattern, LikeHelper.EscapeCharacter) ||
                (c.PhoneNumber != null && EF.Functions.ILike(c.PhoneNumber, pattern, LikeHelper.EscapeCharacter)) ||
                (c.NationalId != null && EF.Functions.ILike(c.NationalId, pattern, LikeHelper.EscapeCharacter)) ||
                (c.EconomicCode != null && EF.Functions.ILike(c.EconomicCode, pattern, LikeHelper.EscapeCharacter)));
        }

        return await ProjectToCompanyDto(query.OrderBy(c => c.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<CompanyDto?> GetByIdAsync(
        int companyId,
        CancellationToken cancellationToken = default)
    {
        return await ProjectToCompanyDto(
                _context.Companies
                    .AsNoTracking()
                    .Where(c => c.Id == companyId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CompanyDto> UpdateAsync(
        UpdateCompanyDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == dto.Id, cancellationToken);

        if (company is null)
            throw new NotFoundException("شرکت", dto.Id);

        var name = dto.Name.Trim();
        var address = NormalizeOptional(dto.Address);
        var phoneNumber = NormalizeOptional(dto.PhoneNumber);
        var email = NormalizeOptional(dto.Email);
        var website = NormalizeOptional(dto.Website);
        var nationalId = NormalizeOptional(dto.NationalId);
        var economicCode = NormalizeOptional(dto.EconomicCode);
        var registrationNumber = NormalizeOptional(dto.RegistrationNumber);

        await EnsureUniqueFieldsAsync(
            excludeCompanyId: dto.Id,
            name: name,
            nationalId: nationalId,
            economicCode: economicCode,
            registrationNumber: registrationNumber,
            cancellationToken: cancellationToken);

        company.Name = name;
        company.Address = address;
        company.PhoneNumber = phoneNumber;
        company.Email = email;
        company.Website = website;
        company.NationalId = nationalId;
        company.EconomicCode = economicCode;
        company.RegistrationNumber = registrationNumber;
        company.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("اطلاعات ثبتی شرکت (شناسه ملی یا کد اقتصادی) تکراری است.");
        }

        return (await GetByIdAsync(company.Id, cancellationToken))!;
    }

    public async Task ActivateAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken);

        if (company is null)
            throw new NotFoundException("شرکت", companyId);

        if (company.IsActive)
            return;

        company.IsActive = true;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken);

        if (company is null)
            throw new NotFoundException("شرکت", companyId);

        if (!company.IsActive)
            return;

        company.IsActive = false;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken);

        if (company is null)
            throw new NotFoundException("شرکت", companyId);

        var hasCustomers = await _context.Customers
            .AnyAsync(c => c.CompanyId == companyId, cancellationToken);

        var hasSales = await _context.Sales
            .AnyAsync(s => s.CompanyId == companyId, cancellationToken);

        if (hasCustomers || hasSales)
            throw new BusinessRuleException("این شرکت دارای مشتری وابسته یا سابقه فاکتور فروش است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.Companies.Remove(company);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود اطلاعات وابسته، امکان حذف این شرکت وجود ندارد.");
        }
    }

    private async Task EnsureUniqueFieldsAsync(
        int? excludeCompanyId,
        string name,
        string? nationalId,
        string? economicCode,
        string? registrationNumber,
        CancellationToken cancellationToken)
    {
        var query = _context.Companies.AsNoTracking();
        if (excludeCompanyId.HasValue)
            query = query.Where(c => c.Id != excludeCompanyId.Value);

        var normalizedName = name.ToLower();
        if (await query.AnyAsync(c => c.Name.ToLower() == normalizedName, cancellationToken))
            throw new BusinessRuleException("شرکتی با این نام قبلاً ثبت شده است.");

        if (nationalId is not null &&
            await query.AnyAsync(c => c.NationalId == nationalId, cancellationToken))
        {
            throw new BusinessRuleException("شرکت دیگری با این شناسه ملی ثبت شده است.");
        }

        if (economicCode is not null &&
            await query.AnyAsync(c => c.EconomicCode == economicCode, cancellationToken))
        {
            throw new BusinessRuleException("شرکت دیگری با این کد اقتصادی ثبت شده است.");
        }

        if (registrationNumber is not null &&
            await query.AnyAsync(c => c.RegistrationNumber == registrationNumber, cancellationToken))
        {
            throw new BusinessRuleException("شرکت دیگری با این شماره ثبت قبلاً ثبت شده است.");
        }
    }

    private static IQueryable<CompanyDto> ProjectToCompanyDto(IQueryable<Company> query)
    {
        return query.Select(c => new CompanyDto
        {
            Id = c.Id,
            Name = c.Name,
            Address = c.Address,
            PhoneNumber = c.PhoneNumber,
            Email = c.Email,
            Website = c.Website,
            NationalId = c.NationalId,
            EconomicCode = c.EconomicCode,
            RegistrationNumber = c.RegistrationNumber,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            CustomersCount = c.Customers.Count,
            SalesCount = c.Sales.Count
        });
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
