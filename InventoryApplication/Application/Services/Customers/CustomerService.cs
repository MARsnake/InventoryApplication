using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Customers;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Customers;
using InventoryApplication.Domain.Entities.CustomersAndCompanies;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.Customers;

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateCustomerDto> _createValidator;
    private readonly IValidator<UpdateCustomerDto> _updateValidator;

    public CustomerService(
        AppDbContext context,
        IValidator<CreateCustomerDto> createValidator,
        IValidator<UpdateCustomerDto> updateValidator)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<CustomerDto> CreateAsync(
        CreateCustomerDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.Name.Trim();
        var phoneNumber = dto.PhoneNumber.Trim();
        var email = NormalizeOptional(dto.Email);
        var address = NormalizeOptional(dto.Address);

        if (dto.CompanyId.HasValue)
            await EnsureCompanyExistsAndActiveAsync(dto.CompanyId.Value, cancellationToken);

        await EnsureUniqueContactAsync(
            excludeCustomerId: null,
            phoneNumber: phoneNumber,
            email: email,
            cancellationToken: cancellationToken);

        var customer = new Customer
        {
            Name = name,
            PhoneNumber = phoneNumber,
            Email = email,
            Address = address,
            CompanyId = dto.CompanyId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("مشتری دیگری با این شماره تماس قبلاً ثبت شده است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("شرکت انتخاب‌شده معتبر نیست.");
        }

        return (await GetByIdAsync(customer.Id, cancellationToken))!;
    }

    public async Task<List<CustomerDto>> GetAllAsync(
        int? companyId = null,
        bool? isActive = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Customers.AsNoTracking();

        if (companyId.HasValue)
            query = query.Where(c => c.CompanyId == companyId.Value);

        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.Name, pattern, LikeHelper.EscapeCharacter) ||
                (c.PhoneNumber != null && EF.Functions.ILike(c.PhoneNumber, pattern, LikeHelper.EscapeCharacter)) ||
                (c.Email != null && EF.Functions.ILike(c.Email, pattern, LikeHelper.EscapeCharacter)) ||
                (c.Company != null && EF.Functions.ILike(c.Company.Name, pattern, LikeHelper.EscapeCharacter)));
        }

        return await ProjectToCustomerDto(query.OrderBy(c => c.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerDto?> GetByIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        return await ProjectToCustomerDto(
                _context.Customers
                    .AsNoTracking()
                    .Where(c => c.Id == customerId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CustomerDto> UpdateAsync(
        UpdateCustomerDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == dto.Id, cancellationToken);

        if (customer is null)
            throw new NotFoundException("مشتری", dto.Id);

        var name = dto.Name.Trim();
        var phoneNumber = dto.PhoneNumber.Trim();
        var email = NormalizeOptional(dto.Email);
        var address = NormalizeOptional(dto.Address);

        if (dto.CompanyId.HasValue)
            await EnsureCompanyExistsAndActiveAsync(dto.CompanyId.Value, cancellationToken);

        await EnsureUniqueContactAsync(
            excludeCustomerId: dto.Id,
            phoneNumber: phoneNumber,
            email: email,
            cancellationToken: cancellationToken);

        customer.Name = name;
        customer.PhoneNumber = phoneNumber;
        customer.Email = email;
        customer.Address = address;
        customer.CompanyId = dto.CompanyId;
        customer.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("مشتری دیگری با این شماره تماس قبلاً ثبت شده است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("شرکت انتخاب‌شده معتبر نیست.");
        }

        return (await GetByIdAsync(customer.Id, cancellationToken))!;
    }

    public async Task ActivateAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);

        if (customer is null)
            throw new NotFoundException("مشتری", customerId);

        if (customer.IsActive)
            return;

        customer.IsActive = true;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);

        if (customer is null)
            throw new NotFoundException("مشتری", customerId);

        if (!customer.IsActive)
            return;

        customer.IsActive = false;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);

        if (customer is null)
            throw new NotFoundException("مشتری", customerId);

        var hasSales = await _context.Sales
            .AnyAsync(s => s.CustomerId == customerId, cancellationToken);

        if (hasSales)
            throw new BusinessRuleException("این مشتری دارای سابقه فاکتور فروش است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.Customers.Remove(customer);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود سوابق فروش وابسته، امکان حذف این مشتری وجود ندارد.");
        }
    }

    private async Task EnsureCompanyExistsAndActiveAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken);

        if (company is null)
            throw new NotFoundException("شرکت", companyId);

        if (!company.IsActive)
            throw new BusinessRuleException($"شرکت «{company.Name}» غیرفعال است و امکان اتصال مشتری به آن وجود ندارد.");
    }

    private async Task EnsureUniqueContactAsync(
        int? excludeCustomerId,
        string phoneNumber,
        string? email,
        CancellationToken cancellationToken)
    {
        var query = _context.Customers.AsNoTracking();
        if (excludeCustomerId.HasValue)
            query = query.Where(c => c.Id != excludeCustomerId.Value);

        if (await query.AnyAsync(c => c.PhoneNumber == phoneNumber, cancellationToken))
            throw new BusinessRuleException("مشتری دیگری با این شماره تماس قبلاً ثبت شده است.");

        if (email is not null)
        {
            var normalizedEmail = email.ToLower();
            if (await query.AnyAsync(c => c.Email != null && c.Email.ToLower() == normalizedEmail, cancellationToken))
                throw new BusinessRuleException("مشتری دیگری با این ایمیل قبلاً ثبت شده است.");
        }
    }

    private static IQueryable<CustomerDto> ProjectToCustomerDto(IQueryable<Customer> query)
    {
        return query.Select(c => new CustomerDto
        {
            Id = c.Id,
            Name = c.Name,
            PhoneNumber = c.PhoneNumber,
            Email = c.Email,
            Address = c.Address,
            CompanyId = c.CompanyId,
            CompanyName = c.Company != null ? c.Company.Name : null,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            SalesCount = c.Sales.Count
        });
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
