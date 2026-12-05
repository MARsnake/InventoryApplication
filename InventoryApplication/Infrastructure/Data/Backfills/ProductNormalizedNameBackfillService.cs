using InventoryApplication.Application.Common.Text;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure.Data.Backfills;

/// <summary>
/// پر کردن دسته‌ای ستون NormalizedName برای رکوردهای قبلی Categories، SubCategories و Products.
/// </summary>
public class ProductNormalizedNameBackfillService
{
    private readonly AppDbContext _context;

    public ProductNormalizedNameBackfillService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> BackfillAsync(int batchSize = 500, CancellationToken cancellationToken = default)
    {
        if (!await _context.Database.CanConnectAsync(cancellationToken))
            return 0;

        var pendingMigrations = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
            return 0;

        var totalUpdated = 0;

        var categories = await _context.Categories.ToListAsync(cancellationToken);
        foreach (var cat in categories)
        {
            var normalized = PersianTextNormalizer.Normalize(cat.Name);
            if (!string.Equals(cat.NormalizedName, normalized, StringComparison.Ordinal))
            {
                cat.NormalizedName = normalized;
                totalUpdated++;
            }
        }

        var subCategories = await _context.SubCategories.ToListAsync(cancellationToken);
        foreach (var sub in subCategories)
        {
            var normalized = PersianTextNormalizer.Normalize(sub.Name);
            if (!string.Equals(sub.NormalizedName, normalized, StringComparison.Ordinal))
            {
                sub.NormalizedName = normalized;
                totalUpdated++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _context.ChangeTracker.Clear();

        var lastId = 0;
        while (true)
        {
            var batch = await _context.Products
                .Where(p => p.Id > lastId)
                .OrderBy(p => p.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
                break;

            var changedInBatch = 0;
            foreach (var product in batch)
            {
                var normalized = PersianTextNormalizer.Normalize(product.Name);
                if (!string.Equals(product.NormalizedName, normalized, StringComparison.Ordinal))
                {
                    product.NormalizedName = normalized;
                    changedInBatch++;
                }
            }

            if (changedInBatch > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                totalUpdated += changedInBatch;
            }

            lastId = batch[^1].Id;
            _context.ChangeTracker.Clear();
        }

        return totalUpdated;
    }
}
