using FluentValidation;
using InventoryApplication.Application.Common.Text;
using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.Products;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Domain.Enum;
using InventoryApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryApplication.Application.Services.Products;

public class ProductService : IProductService
{
    private const int MaxSearchTokens = 5;

    private readonly AppDbContext _context;
    private readonly IValidator<CreateProductDto> _createValidator;
    private readonly IValidator<UpdateProductDto> _updateValidator;
    private readonly IValidator<UpdateProductSalePriceDto> _updateSalePriceValidator;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        AppDbContext context,
        IValidator<CreateProductDto> createValidator,
        IValidator<UpdateProductDto> updateValidator,
        IValidator<UpdateProductSalePriceDto> updateSalePriceValidator,
        ILogger<ProductService> logger)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _updateSalePriceValidator = updateSalePriceValidator;
        _logger = logger;
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);

        var name = dto.ProductName.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description)
            ? null
            : dto.Description.Trim();

        var subCategory = await _context.SubCategories
            .AsNoTracking()
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == dto.SubCategoryId);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", dto.SubCategoryId);

        if (!subCategory.IsActive)
            throw new BusinessRuleException("امکان ثبت محصول در زیردسته‌بندی غیرفعال وجود ندارد.");

        if (!subCategory.Category.IsActive)
            throw new BusinessRuleException("امکان ثبت محصول در دسته‌بندی غیرفعال وجود ندارد.");

        var duplicateExists = await _context.Products
            .AnyAsync(p => p.SubCategoryId == dto.SubCategoryId && p.NormalizedName == normalizedName);

        if (duplicateExists)
            throw new BusinessRuleException("محصولی با این نام در این زیردسته‌بندی قبلاً ثبت شده است.");

        var sku = await GenerateSkuAsync(dto.SubCategoryId);

        // هنگام تعریف اولیه محصول، فقط شناسنامه کالا ثبت می‌شود و SalePrice برابر null است
        // تا با ورود اولین محموله خرید (Purchase -> StockLot) یا قیمت‌گذاری مجزا مقداردهی شود.
        var product = new Product
        {
            Name = name,
            NormalizedName = normalizedName,
            Sku = sku,
            Description = description,
            SalePrice = null,
            Unit = dto.Unit,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SubCategoryId = dto.SubCategoryId
        };

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("کد کالا (SKU) یا نام محصول در این زیردسته‌بندی تکراری است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("زیردسته‌بندی انتخاب‌شده معتبر نیست.");
        }

        return new ProductDto
        {
            Id = product.Id,
            ProductName = product.Name,
            Sku = product.Sku,
            Description = product.Description,
            SalePrice = product.SalePrice,
            Quantity = 0m,
            Unit = product.Unit,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt,
            SubCategoryId = subCategory.Id,
            SubCategoryName = subCategory.Name,
            CategoryId = subCategory.CategoryId,
            CategoryName = subCategory.Category.Name
        };
    }

    public async Task<List<ProductDto>> GetAllAsync(bool? isActive = null)
    {
        var query = _context.Products.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(p => p.IsActive == isActive.Value);

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                ProductName = p.Name,
                Sku = p.Sku,
                Description = p.Description,
                SalePrice = p.SalePrice,
                Quantity = p.PurchaseItems
                    .Where(pi => pi.StockLot != null)
                    .Sum(pi => pi.StockLot!.RemainingQuantity),
                Unit = p.Unit,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                SubCategoryId = p.SubCategoryId,
                SubCategoryName = p.SubCategory.Name,
                CategoryId = p.SubCategory.CategoryId,
                CategoryName = p.SubCategory.Category.Name
            })
            .ToListAsync();
    }

    public async Task<ProductDto?> GetByIdAsync(int productId)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                ProductName = p.Name,
                Sku = p.Sku,
                Description = p.Description,
                SalePrice = p.SalePrice,
                Quantity = p.PurchaseItems
                    .Where(pi => pi.StockLot != null)
                    .Sum(pi => pi.StockLot!.RemainingQuantity),
                Unit = p.Unit,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                SubCategoryId = p.SubCategoryId,
                SubCategoryName = p.SubCategory.Name,
                CategoryId = p.SubCategory.CategoryId,
                CategoryName = p.SubCategory.Category.Name
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ProductDto> UpdateAsync(UpdateProductDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);

        var name = dto.ProductName.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description)
            ? null
            : dto.Description.Trim();

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == dto.Id);

        if (product is null)
            throw new NotFoundException("محصول", dto.Id);

        var subCategory = await _context.SubCategories
            .AsNoTracking()
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == dto.SubCategoryId);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", dto.SubCategoryId);

        if (!subCategory.IsActive)
            throw new BusinessRuleException("امکان انتقال محصول به زیردسته‌بندی غیرفعال وجود ندارد.");

        if (!subCategory.Category.IsActive)
            throw new BusinessRuleException("امکان انتقال محصول به دسته‌بندی غیرفعال وجود ندارد.");

        var duplicateExists = await _context.Products
            .AnyAsync(p => p.Id != dto.Id
                && p.SubCategoryId == dto.SubCategoryId
                && p.NormalizedName == normalizedName);

        if (duplicateExists)
            throw new BusinessRuleException("محصول دیگری با این نام در این زیردسته‌بندی ثبت شده است.");

        product.Name = name;
        product.NormalizedName = normalizedName;
        product.Description = description;
        product.SubCategoryId = dto.SubCategoryId;
        product.Unit = dto.Unit;
        product.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("محصول دیگری با این نام در این زیردسته‌بندی ثبت شده است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("زیردسته‌بندی انتخاب‌شده معتبر نیست.");
        }

        var totalQuantity = await _context.StockLots
            .Where(l => l.PurchaseItem.ProductId == product.Id)
            .SumAsync(l => (decimal?)l.RemainingQuantity) ?? 0m;

        return new ProductDto
        {
            Id = product.Id,
            ProductName = product.Name,
            Sku = product.Sku,
            Description = product.Description,
            SalePrice = product.SalePrice,
            Quantity = totalQuantity,
            Unit = product.Unit,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt,
            SubCategoryId = subCategory.Id,
            SubCategoryName = subCategory.Name,
            CategoryId = subCategory.CategoryId,
            CategoryName = subCategory.Category.Name
        };
    }

    public async Task<ProductDto> UpdateSalePriceAsync(UpdateProductSalePriceDto dto)
    {
        await _updateSalePriceValidator.ValidateAndThrowAsync(dto);

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId);

        if (product is null)
            throw new NotFoundException("محصول", dto.ProductId);

        var description = string.IsNullOrWhiteSpace(dto.Description)
            ? (product.SalePrice is null ? "ثبت اولین قیمت فروش پیشنهادی" : "تغییر قیمت فروش پیشنهادی")
            : dto.Description.Trim();

        if (product.SalePrice != dto.NewSalePrice)
        {
            var now = DateTime.UtcNow;

            _context.ProductPriceHistories.Add(new ProductPriceHistory
            {
                ProductId = product.Id,
                OldSalePrice = product.SalePrice,
                NewSalePrice = dto.NewSalePrice,
                ChangedAt = now,
                Description = description
            });

            product.SalePrice = dto.NewSalePrice;
            product.UpdatedAt = now;

            await _context.SaveChangesAsync();
        }

        return (await GetByIdAsync(product.Id))!;
    }

    public async Task DeactivateAsync(int productId)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        if (!product.IsActive)
            return;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task ActivateAsync(int productId)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        if (product.IsActive)
            return;

        product.IsActive = true;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int productId)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        var hasPurchases = await _context.PurchaseItems
            .AnyAsync(pi => pi.ProductId == productId);

        var hasSales = await _context.SaleItems
            .AnyAsync(si => si.ProductId == productId);

        if (hasPurchases || hasSales)
            throw new BusinessRuleException("این محصول دارای سابقه خرید یا فروش است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        var priceHistories = await _context.ProductPriceHistories
            .Where(h => h.ProductId == productId)
            .ToListAsync();

        _context.ProductPriceHistories.RemoveRange(priceHistories);
        _context.Products.Remove(product);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("به دلیل وجود سوابق وابسته، امکان حذف این محصول وجود ندارد.");
        }
    }

    public List<UnitOptionDto> GetUnitOptions()
    {
        return Enum.GetValues<UnitType>()
            .Select(u => new UnitOptionDto
            {
                Value = u,
                Name = u.GetName()
            })
            .ToList();
    }

    public async Task<List<SimilarProductSuggestionDto>> SearchSimilarProductsAsync(
        int subCategoryId,
        string? searchTerm,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        if (subCategoryId <= 0)
            return [];

        var normalized = PersianTextNormalizer.Normalize(searchTerm);
        if (normalized.Length < 2)
            return [];

        var take = Math.Clamp(maxResults, 1, 20);
        var startsWithPattern = $"{LikeHelper.EscapeLikePattern(normalized)}%";

        var allTokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (allTokens.Length > MaxSearchTokens)
        {
            _logger.LogDebug(
                "عبارت جستجوی محصولات مشابه دارای {TokenCount} کلمه بود و به {MaxTokens} کلمه اول محدود شد. SubCategoryId={SubCategoryId}",
                allTokens.Length,
                MaxSearchTokens,
                subCategoryId);
        }

        var tokens = allTokens.Take(MaxSearchTokens).ToArray();

        var query = _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive && p.SubCategoryId == subCategoryId);

        foreach (var token in tokens)
        {
            var tokenPattern = $"%{LikeHelper.EscapeLikePattern(token)}%";
            query = query.Where(p => EF.Functions.ILike(
                p.NormalizedName,
                tokenPattern,
                LikeHelper.EscapeCharacter));
        }

        return await query
            .OrderByDescending(p => p.NormalizedName == normalized)
            .ThenByDescending(p => EF.Functions.ILike(
                p.NormalizedName,
                startsWithPattern,
                LikeHelper.EscapeCharacter))
            .ThenBy(p => p.NormalizedName)
            .Take(take)
            .Select(p => new SimilarProductSuggestionDto
            {
                Id = p.Id,
                ProductName = p.Name,
                Sku = p.Sku,
                SalePrice = p.SalePrice,
                Unit = p.Unit,
                Quantity = p.PurchaseItems
                    .Where(pi => pi.StockLot != null)
                    .Sum(pi => pi.StockLot!.RemainingQuantity),
                Description = p.Description,
                SubCategoryId = p.SubCategoryId,
                SubCategoryName = p.SubCategory.Name,
                CategoryName = p.SubCategory.Category.Name,
                IsExactMatch = p.NormalizedName == normalized
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductDto>> SearchAsync(
        string? searchTerm = null,
        int? categoryId = null,
        int? subCategoryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Products.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(p => p.IsActive == isActive.Value);

        if (categoryId.HasValue)
            query = query.Where(p => p.SubCategory.CategoryId == categoryId.Value);

        if (subCategoryId.HasValue)
            query = query.Where(p => p.SubCategoryId == subCategoryId.Value);

        var normalizedSearch = PersianTextNormalizer.Normalize(searchTerm);
        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            var tokens = normalizedSearch
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(MaxSearchTokens)
                .ToArray();

            foreach (var token in tokens)
            {
                var pattern = $"%{LikeHelper.EscapeLikePattern(token)}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.NormalizedName, pattern, LikeHelper.EscapeCharacter) ||
                    EF.Functions.ILike(p.Sku, pattern, LikeHelper.EscapeCharacter));
            }
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                ProductName = p.Name,
                Sku = p.Sku,
                Description = p.Description,
                SalePrice = p.SalePrice,
                Quantity = p.PurchaseItems
                    .Where(pi => pi.StockLot != null)
                    .Sum(pi => pi.StockLot!.RemainingQuantity),
                Unit = p.Unit,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                SubCategoryId = p.SubCategoryId,
                SubCategoryName = p.SubCategory.Name,
                CategoryId = p.SubCategory.CategoryId,
                CategoryName = p.SubCategory.Category.Name
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductPriceHistoryDto>> GetPriceHistoryAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ProductPriceHistories
            .AsNoTracking()
            .Where(h => h.ProductId == productId)
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new ProductPriceHistoryDto
            {
                Id = h.Id,
                OldSalePrice = h.OldSalePrice,
                NewSalePrice = h.NewSalePrice,
                ChangedAt = h.ChangedAt,
                Description = h.Description
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<string> GenerateSkuAsync(int subCategoryId)
    {
        while (true)
        {
            var code = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var sku = $"PRD-{subCategoryId:D3}-{code}";

            var exists = await _context.Products.AnyAsync(p => p.Sku == sku);
            if (!exists)
                return sku;
        }
    }
}
