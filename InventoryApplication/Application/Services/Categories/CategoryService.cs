using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Categories;
using InventoryApplication.Application.DTOs.SubCategories;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Categories;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Application.Services.Categories;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _context;
    private readonly IValidator<CreateCategoryDto> _createValidator;
    private readonly IValidator<UpdateCategoryDto> _updateValidator;

    public CategoryService(
        AppDbContext context,
        IValidator<CreateCategoryDto> createValidator,
        IValidator<UpdateCategoryDto> updateValidator)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<CategoryDto> CreateAsync(
        CreateCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.Name.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var exists = await _context.Categories
            .AnyAsync(c => c.NormalizedName == normalizedName, cancellationToken);

        if (exists)
            throw new BusinessRuleException("دسته‌بندی با این نام قبلاً ثبت شده است.");

        var category = new Category
        {
            Name = name,
            NormalizedName = normalizedName,
            Description = description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(category);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("دسته‌بندی با این نام قبلاً ثبت شده است.");
        }

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt
        };
    }

    public async Task<List<CategoryDto>> GetAllAsync(
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Categories.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                SubCategories = c.SubCategories
                    .OrderBy(s => s.Name)
                    .Select(s => new SubCategorySummaryDto
                    {
                        Id = s.Id,
                        Name = s.Name
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto?> GetByIdAsync(
        int categoryId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == categoryId)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                SubCategories = c.SubCategories
                    .OrderBy(s => s.Name)
                    .Select(s => new SubCategorySummaryDto
                    {
                        Id = s.Id,
                        Name = s.Name
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CategoryDto> UpdateAsync(
        UpdateCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == dto.Id, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", dto.Id);

        var name = dto.Name.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var exists = await _context.Categories
            .AnyAsync(c => c.Id != dto.Id && c.NormalizedName == normalizedName, cancellationToken);

        if (exists)
            throw new BusinessRuleException("دسته‌بندی دیگری با این نام ثبت شده است.");

        category.Name = name;
        category.NormalizedName = normalizedName;
        category.Description = description;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("دسته‌بندی دیگری با این نام ثبت شده است.");
        }

        return (await GetByIdAsync(category.Id, cancellationToken))!;
    }

    public async Task ActivateAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", categoryId);

        if (category.IsActive)
            return;

        category.IsActive = true;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", categoryId);

        if (!category.IsActive)
            return;

        category.IsActive = false;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);

        if (category is null)
            throw new NotFoundException("دسته‌بندی", categoryId);

        var hasSubCategories = await _context.SubCategories
            .AnyAsync(s => s.CategoryId == categoryId, cancellationToken);

        if (hasSubCategories)
            throw new BusinessRuleException("این دسته‌بندی دارای زیردسته‌بندی است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.Categories.Remove(category);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود اطلاعات وابسته، امکان حذف این دسته‌بندی وجود ندارد.");
        }
    }
}
