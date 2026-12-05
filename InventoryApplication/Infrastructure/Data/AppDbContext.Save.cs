using InventoryApplication.Application.Common.Text;
using InventoryApplication.Domain.Entities.Products;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure.Data;

public partial class AppDbContext
{
    public override int SaveChanges()
    {
        UpdateProductNormalizedNames();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateProductNormalizedNames();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateProductNormalizedNames();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        UpdateProductNormalizedNames();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateProductNormalizedNames()
    {
        foreach (var entry in ChangeTracker.Entries<Product>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                continue;
            }

            if (entry.State == EntityState.Modified)
            {
                var nameProperty = entry.Property(p => p.Name);

                if (nameProperty.IsModified &&
                    !string.Equals(nameProperty.OriginalValue, nameProperty.CurrentValue, StringComparison.Ordinal))
                {
                    entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                }
            }
        }
    }
}
