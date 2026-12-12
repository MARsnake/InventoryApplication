using InventoryApplication.Application.Common.Text;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Domain.Entities.Purchases;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure.Data;

public partial class AppDbContext
{
    public override int SaveChanges()
    {
        UpdateNormalizedNames();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateNormalizedNames();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateNormalizedNames();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        UpdateNormalizedNames();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateNormalizedNames()
    {
        foreach (var entry in ChangeTracker.Entries<Product>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
            }
            else if (entry.State == EntityState.Modified)
            {
                var nameProp = entry.Property(p => p.Name);
                if (nameProp.IsModified &&
                    !string.Equals(nameProp.OriginalValue, nameProp.CurrentValue, StringComparison.Ordinal))
                {
                    entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<Category>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
            }
            else if (entry.State == EntityState.Modified)
            {
                var nameProp = entry.Property(c => c.Name);
                if (nameProp.IsModified &&
                    !string.Equals(nameProp.OriginalValue, nameProp.CurrentValue, StringComparison.Ordinal))
                {
                    entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<SubCategory>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
            }
            else if (entry.State == EntityState.Modified)
            {
                var nameProp = entry.Property(s => s.Name);
                if (nameProp.IsModified &&
                    !string.Equals(nameProp.OriginalValue, nameProp.CurrentValue, StringComparison.Ordinal))
                {
                    entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<Supplier>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
            }
            else if (entry.State == EntityState.Modified)
            {
                var nameProp = entry.Property(s => s.Name);
                if (nameProp.IsModified &&
                    !string.Equals(nameProp.OriginalValue, nameProp.CurrentValue, StringComparison.Ordinal))
                {
                    entry.Entity.NormalizedName = PersianTextNormalizer.Normalize(entry.Entity.Name);
                }
            }
        }
    }
}
