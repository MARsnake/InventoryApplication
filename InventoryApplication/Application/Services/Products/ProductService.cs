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
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        AppDbContext context,
        IValidator<CreateProductDto> createValidator,
        IValidator<UpdateProductDto> updateValidator,
        ILogger<ProductService> logger)
    {
        _context = context;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<ProductDto> CreateAsync(
        CreateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.ProductName.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description)
            ? null
            : dto.Description.Trim();

        var subCategory = await _context.SubCategories
            .AsNoTracking()
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == dto.SubCategoryId, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", dto.SubCategoryId);

        if (!subCategory.IsActive)
            throw new BusinessRuleException("امکان ثبت محصول در زیردسته‌بندی غیرفعال وجود ندارد.");

        if (!subCategory.Category.IsActive)
            throw new BusinessRuleException("امکان ثبت محصول در دسته‌بندی غیرفعال وجود ندارد.");

        var duplicateExists = await _context.Products
            .AnyAsync(
                p => p.SubCategoryId == dto.SubCategoryId && p.NormalizedName == normalizedName,
                cancellationToken);

        if (duplicateExists)
            throw new BusinessRuleException("محصولی با این نام در این زیردسته‌بندی قبلاً ثبت شده است.");

        var sku = await GenerateSkuAsync(dto.SubCategoryId, cancellationToken);

        // فقط شناسنامه خالص کالا ثبت می‌شود؛ قیمت خرید، قیمت فروش و موجودی با ثبت و تأیید محموله (StockLot) ایجاد می‌شوند.
        var product = new Product
        {
            Name = name,
            NormalizedName = normalizedName,
            Sku = sku,
            Description = description,
            Unit = dto.Unit!.Value,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SubCategoryId = dto.SubCategoryId
        };

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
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
            Unit = product.Unit,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt,
            SubCategoryId = subCategory.Id,
            SubCategoryName = subCategory.Name,
            CategoryId = subCategory.CategoryId,
            CategoryName = subCategory.Category.Name,
            TotalQuantity = 0m,
            StockLots = []
        };
    }

    public Task<List<ProductDto>> GetAllAsync(
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        return SearchAsync(
            searchTerm: null,
            categoryId: null,
            subCategoryId: null,
            isActive: isActive,
            cancellationToken: cancellationToken);
    }

    public async Task<ProductDto?> GetByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await ProjectToProductDto(
                _context.Products
                    .AsNoTracking()
                    .Where(p => p.Id == productId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(
        UpdateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, cancellationToken);

        var name = dto.ProductName.Trim();
        var normalizedName = PersianTextNormalizer.Normalize(name);
        var description = string.IsNullOrWhiteSpace(dto.Description)
            ? null
            : dto.Description.Trim();

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == dto.Id, cancellationToken);

        if (product is null)
            throw new NotFoundException("محصول", dto.Id);

        var subCategory = await _context.SubCategories
            .AsNoTracking()
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == dto.SubCategoryId, cancellationToken);

        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", dto.SubCategoryId);

        if (!subCategory.IsActive)
            throw new BusinessRuleException("امکان انتقال محصول به زیردسته‌بندی غیرفعال وجود ندارد.");

        if (!subCategory.Category.IsActive)
            throw new BusinessRuleException("امکان انتقال محصول به دسته‌بندی غیرفعال وجود ندارد.");

        var duplicateExists = await _context.Products
            .AnyAsync(
                p => p.Id != dto.Id
                    && p.SubCategoryId == dto.SubCategoryId
                    && p.NormalizedName == normalizedName,
                cancellationToken);

        if (duplicateExists)
            throw new BusinessRuleException("محصول دیگری با این نام در این زیردسته‌بندی ثبت شده است.");

        if (product.Unit != dto.Unit)
        {
            var hasHistory = await _context.PurchaseItems
                .AnyAsync(pi => pi.ProductId == product.Id, cancellationToken)
                || await _context.SaleItems
                .AnyAsync(si => si.ProductId == product.Id, cancellationToken);

            if (hasHistory)
                throw new BusinessRuleException("برای کالایی که دارای سابقه خرید یا فروش است، امکان تغییر واحد اندازه‌گیری وجود ندارد.");
        }

        product.Name = name;
        product.NormalizedName = normalizedName;
        product.Description = description;
        product.SubCategoryId = dto.SubCategoryId;
        product.Unit = dto.Unit;
        product.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BusinessRuleException("محصول دیگری با این نام در این زیردسته‌بندی ثبت شده است.");
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException("زیردسته‌بندی انتخاب‌شده معتبر نیست.");
        }

        return (await GetByIdAsync(product.Id, cancellationToken))!;
    }

    public async Task DeactivateAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        if (!product.IsActive)
            return;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ActivateAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.SubCategory)
                .ThenInclude(s => s.Category)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        if (product.IsActive)
            return;

        if (!product.SubCategory.Category.IsActive)
            throw new BusinessRuleException("امکان فعال‌سازی محصول در حالی که دسته‌بندی والد آن غیرفعال است وجود ندارد.");

        if (!product.SubCategory.IsActive)
            throw new BusinessRuleException("امکان فعال‌سازی محصول در حالی که زیردسته‌بندی والد آن غیرفعال است وجود ندارد.");

        product.IsActive = true;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
            throw new NotFoundException("محصول", productId);

        var hasPurchases = await _context.PurchaseItems
            .AnyAsync(pi => pi.ProductId == productId, cancellationToken);

        var hasSales = await _context.SaleItems
            .AnyAsync(si => si.ProductId == productId, cancellationToken);

        if (hasPurchases || hasSales)
            throw new BusinessRuleException("این محصول دارای سابقه خرید یا فروش است و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.");

        _context.Products.Remove(product);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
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
                Unit = p.Unit,
                TotalQuantity = p.PurchaseItems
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

        return await ProjectToProductDto(query.OrderBy(p => p.Name))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<ProductDto> ProjectToProductDto(IQueryable<Product> query)
    {
        return query.Select(p => new ProductDto
        {
            Id = p.Id,
            ProductName = p.Name,
            Sku = p.Sku,
            Description = p.Description,
            Unit = p.Unit,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            SubCategoryId = p.SubCategoryId,
            SubCategoryName = p.SubCategory.Name,
            CategoryId = p.SubCategory.CategoryId,
            CategoryName = p.SubCategory.Category.Name,
            TotalQuantity = p.PurchaseItems
                .Where(pi => pi.StockLot != null)
                .Sum(pi => pi.StockLot!.RemainingQuantity),
            StockLots = p.PurchaseItems
                .Where(pi => pi.StockLot != null && pi.StockLot.RemainingQuantity > 0)
                .OrderBy(pi => pi.Purchase.PurchaseDate)
                .Select(pi => new ProductStockLotSummaryDto
                {
                    StockLotId = pi.StockLot!.Id,
                    PurchaseId = pi.PurchaseId,
                    PurchaseNumber = pi.Purchase.PurchaseNumber,
                    PurchaseDate = pi.Purchase.PurchaseDate,
                    SupplierId = pi.Purchase.SupplierId,
                    SupplierName = pi.Purchase.Supplier.Name,
                    InitialQuantity = pi.StockLot.InitialQuantity,
                    RemainingQuantity = pi.StockLot.RemainingQuantity,
                    UnitBasePrice = pi.UnitBasePrice,
                    DiscountPercent = pi.DiscountPercent,
                    DiscountAmount = pi.DiscountAmount,
                    PurchasePrice = pi.StockLot.PurchasePrice,
                    LatestMarketPurchasePrice = pi.StockLot.PriceHistories
                        .OrderByDescending(h => h.ChangedAt)
                        .ThenByDescending(h => h.Id)
                        .Select(h => (decimal?)h.NewPurchasePrice)
                        .FirstOrDefault() ?? pi.StockLot.PurchasePrice,
                    SuggestedSalePrice = pi.StockLot.SuggestedSalePrice,
                    IsGift = pi.IsGift
                })
                .ToList()
        });
    }

    private async Task<string> GenerateSkuAsync(int subCategoryId, CancellationToken cancellationToken)
    {
        while (true)
        {
            var code = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var sku = $"PRD-{subCategoryId:D3}-{code}";

            var exists = await _context.Products.AnyAsync(p => p.Sku == sku, cancellationToken);
            if (!exists)
                return sku;
        }
    }
}
