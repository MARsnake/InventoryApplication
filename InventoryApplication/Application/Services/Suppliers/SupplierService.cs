using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Suppliers;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Suppliers;
using InventoryApplication.Domain.Entities.Purchases;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.Suppliers;

public class SupplierService : ISupplierService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateSupplierDto> _createValidator;
    private readonly IValidator<UpdateSupplierDto> _updateValidator;

    public SupplierService(
        AppDbContext context,
        IValidator<CreateSupplierDto> createValidator,
        IValidator<UpdateSupplierDto> updateValidator)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<SupplierDto> CreateAsync(
        CreateSupplierDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.Name.Trim();
        var phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        var address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var normalizedName = PersianTextNormalizer.Normalize(name);
        var duplicateExists = await _context.Suppliers
            .AnyAsync(s => s.NormalizedName == normalizedName, cancellationToken);

        if (duplicateExists)
            throw new BusinessRuleException("تأمین‌کننده‌ای با این نام قبلاً ثبت شده است.");

        var supplier = new Supplier
        {
            Name = name,
            NormalizedName = normalizedName,
            Phone = phone,
            Address = address,
            Description = description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Suppliers.Add(supplier);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("تأمین‌کننده‌ای با این نام قبلاً ثبت شده است.");
        }

        return new SupplierDto
        {
            Id = supplier.Id,
            Name = supplier.Name,
            Phone = supplier.Phone,
            Address = supplier.Address,
            Description = supplier.Description,
            IsActive = supplier.IsActive,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt,
            PurchasesCount = 0
        };
    }

    public async Task<List<SupplierDto>> GetAllAsync(
        string? searchTerm = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(s => s.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var rawPattern = $"%{LikeHelper.EscapeLikePattern(searchTerm.Trim())}%";
            var normalizedSearch = PersianTextNormalizer.Normalize(searchTerm);
            var normalizedPattern = $"%{LikeHelper.EscapeLikePattern(normalizedSearch)}%";

            query = query.Where(s =>
                EF.Functions.ILike(s.NormalizedName, normalizedPattern, LikeHelper.EscapeCharacter) ||
                (s.Phone != null && EF.Functions.ILike(s.Phone, rawPattern, LikeHelper.EscapeCharacter)));
        }

        return await query
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto
            {
                Id = s.Id,
                Name = s.Name,
                Phone = s.Phone,
                Address = s.Address,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                PurchasesCount = s.Purchases.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SupplierDto?> GetByIdAsync(
        int supplierId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == supplierId)
            .Select(s => new SupplierDto
            {
                Id = s.Id,
                Name = s.Name,
                Phone = s.Phone,
                Address = s.Address,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                PurchasesCount = s.Purchases.Count
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SupplierDto> UpdateAsync(
        UpdateSupplierDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == dto.Id, cancellationToken);

        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", dto.Id);

        var name = dto.Name.Trim();
        var phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        var address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var normalizedName = PersianTextNormalizer.Normalize(name);
        var duplicateExists = await _context.Suppliers
            .AnyAsync(s => s.Id != dto.Id && s.NormalizedName == normalizedName, cancellationToken);

        if (duplicateExists)
            throw new BusinessRuleException("تأمین‌کننده دیگری با این نام ثبت شده است.");

        supplier.Name = name;
        supplier.NormalizedName = normalizedName;
        supplier.Phone = phone;
        supplier.Address = address;
        supplier.Description = description;
        supplier.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("تأمین‌کننده دیگری با این نام ثبت شده است.");
        }

        return (await GetByIdAsync(supplier.Id, cancellationToken))!;
    }

    public async Task ActivateAsync(int supplierId, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken);

        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", supplierId);

        if (supplier.IsActive)
            return;

        supplier.IsActive = true;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int supplierId, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken);

        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", supplierId);

        if (!supplier.IsActive)
            return;

        supplier.IsActive = false;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int supplierId, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken);

        if (supplier is null)
            throw new NotFoundException("تأمین‌کننده", supplierId);

        var hasPurchases = await _context.Purchases
            .AnyAsync(p => p.SupplierId == supplierId, cancellationToken);

        if (hasPurchases)
            throw new BusinessRuleException("این تأمین‌کننده دارای سابقه خرید است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.Suppliers.Remove(supplier);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود اسناد خرید وابسته، امکان حذف این تأمین‌کننده وجود ندارد.");
        }
    }
}
