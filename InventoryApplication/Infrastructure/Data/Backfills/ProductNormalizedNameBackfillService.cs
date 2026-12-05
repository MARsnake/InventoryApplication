using InventoryApplication.Application.Common.Text;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure.Data.Backfills;

/// <summary>
/// سرویس یک‌باره برای پر کردن ستون NormalizedName در محصولات قدیمی به‌صورت دسته‌ای (Batch).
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
        var totalUpdated = 0;
        var lastId = 0;

        while (true)
        {
            var batch = await _context.Products
                .Where(p => p.Id > lastId && p.NormalizedName == string.Empty)
                .OrderBy(p => p.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
                break;

            foreach (var product in batch)
            {
                product.NormalizedName = PersianTextNormalizer.Normalize(product.Name);
            }

            await _context.SaveChangesAsync(cancellationToken);

            totalUpdated += batch.Count;
            lastId = batch[^1].Id;

            _context.ChangeTracker.Clear();
        }

        return totalUpdated;
    }
}
