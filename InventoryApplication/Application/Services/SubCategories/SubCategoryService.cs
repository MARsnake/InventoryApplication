using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Categories;
using InventoryApplication.Application.DTOs.SubCategories;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.SubCategories;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.SubCategories;

public class SubCategoryService : ISubCategoryService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateSubCategoryDto> _createValidator;
    private readonly IValidator<UpdateSubCategoryDto> _updateValidator;

    public SubCategoryService(
        AppDbContext context,
        IValidator<CreateSubCategoryDto> createValidator,
        IValidator<UpdateSubCategoryDto> updateValidator)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<SubCategoryDto> CreateAsync(
        CreateSubCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var category = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dto.CategoryId, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", dto.CategoryId);

        if (!category.IsActive)
            throw new BusinessRuleException("امکان ثبت زیردسته‌بندی در دسته‌بندی غیرفعال وجود ندارد.");

        var name = dto.Name.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var exists = await _context.SubCategories
            .AnyAsync(s => s.CategoryId == dto.CategoryId && s.NormalizedName == normalizedName, cancellationToken);

        if (exists)
            throw new BusinessRuleException("زیردسته‌بندی با این نام در این دسته‌بندی قبلاً ثبت شده است.");

        var subCategory = new SubCategory
        {
            Name = name,
            NormalizedName = normalizedName,
            Description = description,
            CategoryId = dto.CategoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.SubCategories.Add(subCategory);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("زیردسته‌بندی با این نام در این دسته‌بندی قبلاً ثبت شده است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("دسته‌بندی انتخاب‌شده معتبر نیست.");
        }

        return new SubCategoryDto
        {
            Id = subCategory.Id,
            Name = subCategory.Name,
            Description = subCategory.Description,
            IsActive = subCategory.IsActive,
            CreatedAt = subCategory.CreatedAt,
            Category = new CategorySummaryDto
            {
                Id = category.Id,
                Name = category.Name
            }
        };
    }

    public async Task<List<SubCategoryDto>> GetAllAsync(
        int? categoryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SubCategories.AsNoTracking();

        if (categoryId.HasValue)
            query = query.Where(s => s.CategoryId == categoryId.Value);

        if (isActive.HasValue)
            query = query.Where(s => s.IsActive == isActive.Value);

        return await query
            .OrderBy(s => s.Category.Name)
            .ThenBy(s => s.Name)
            .Select(s => new SubCategoryDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                Category = new CategorySummaryDto
                {
                    Id = s.Category.Id,
                    Name = s.Category.Name
                }
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SubCategoryDto?> GetByIdAsync(
        int subCategoryId,
        CancellationToken cancellationToken = default)
    {
        return await _context.SubCategories
            .AsNoTracking()
            .Where(s => s.Id == subCategoryId)
            .Select(s => new SubCategoryDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                Category = new CategorySummaryDto
                {
                    Id = s.Category.Id,
                    Name = s.Category.Name
                }
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SubCategoryDto> UpdateAsync(
        UpdateSubCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var subCategory = await _context.SubCategories
            .FirstOrDefaultAsync(s => s.Id == dto.Id, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", dto.Id);

        var category = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dto.CategoryId, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", dto.CategoryId);

        if (!category.IsActive)
            throw new BusinessRuleException("امکان انتقال زیردسته‌بندی به دسته‌بندی غیرفعال وجود ندارد.");

        var name = dto.Name.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var exists = await _context.SubCategories
            .AnyAsync(
                s => s.Id != dto.Id && s.CategoryId == dto.CategoryId && s.NormalizedName == normalizedName,
                cancellationToken);

        if (exists)
            throw new BusinessRuleException("زیردسته‌بندی دیگری با این نام در این دسته‌بندی ثبت شده است.");

        subCategory.Name = name;
        subCategory.NormalizedName = normalizedName;
        subCategory.Description = description;
        subCategory.CategoryId = dto.CategoryId;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("زیردسته‌بندی دیگری با این نام در این دسته‌بندی ثبت شده است.");
        }

        return (await GetByIdAsync(subCategory.Id, cancellationToken))!;
    }

    public async Task ActivateAsync(int subCategoryId, CancellationToken cancellationToken = default)
    {
        var subCategory = await _context.SubCategories
            .FirstOrDefaultAsync(s => s.Id == subCategoryId, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", subCategoryId);

        if (subCategory.IsActive)
            return;

        var categoryIsActive = await _context.Categories
            .Where(c => c.Id == subCategory.CategoryId)
            .Select(c => c.IsActive)
            .FirstAsync(cancellationToken);

        if (!categoryIsActive)
            throw new BusinessRuleException("امکان فعال‌سازی زیردسته‌بندی در حالی که دسته‌بندی والد آن غیرفعال است وجود ندارد.");

        subCategory.IsActive = true;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int subCategoryId, CancellationToken cancellationToken = default)
    {
        var subCategory = await _context.SubCategories
            .FirstOrDefaultAsync(s => s.Id == subCategoryId, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", subCategoryId);

        if (!subCategory.IsActive)
            return;

        subCategory.IsActive = false;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int subCategoryId, CancellationToken cancellationToken = default)
    {
        var subCategory = await _context.SubCategories
            .FirstOrDefaultAsync(s => s.Id == subCategoryId, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", subCategoryId);

        var hasProducts = await _context.Products
            .AnyAsync(p => p.SubCategoryId == subCategoryId, cancellationToken);

        if (hasProducts)
            throw new BusinessRuleException("این زیردسته‌بندی دارای محصول است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.SubCategories.Remove(subCategory);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود محصولات وابسته، امکان حذف این زیردسته‌بندی وجود ندارد.");
        }
    }
}
