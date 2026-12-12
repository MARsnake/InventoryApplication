using InventoryApplication.Domain.Entities.Auth;
using InventoryApplication.Domain.Entities.CustomersAndCompanies;
using InventoryApplication.Domain.Entities.Inventory;
using InventoryApplication.Domain.Entities.Products;
using InventoryApplication.Domain.Entities.Purchases;
using InventoryApplication.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure.Data;

public partial class AppDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<SubCategory> SubCategories { get; set; }
    public DbSet<ProductPriceHistory> ProductPriceHistories { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<Purchase> Purchases { get; set; }
    public DbSet<PurchaseItem> PurchaseItems { get; set; }
    public DbSet<StockLot> StockLots { get; set; }
    public DbSet<Sale> Sales { get; set; }
    public DbSet<SaleItem> SaleItems { get; set; }
    public DbSet<SaleItemAllocation> SaleItemAllocations { get; set; }
    public DbSet<SaleReturn> SaleReturns { get; set; }
    public DbSet<SaleReturnItem> SaleReturnItems { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<User> Users { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("pg_trgm"); // برای ILike و جستجوی noncasesensitive

        // Product (Pure catalog definition - quantities and prices live on StockLots)
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Unit)
                .HasConversion<string>();

            entity.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(p => p.NormalizedName)
                .IsRequired()
                .HasDefaultValue(string.Empty);

            entity.HasIndex(p => p.NormalizedName)
                .HasDatabaseName("IX_Products_NormalizedName_Trgm")
                .HasMethod("gin")
                .HasOperators("gin_trgm_ops");

            entity.HasIndex(p => new { p.SubCategoryId, p.IsActive })
                .HasDatabaseName("IX_Products_SubCategoryId_IsActive");

            entity.HasIndex(p => new { p.SubCategoryId, p.NormalizedName })
                .HasDatabaseName("IX_Products_SubCategoryId_NormalizedName")
                .IsUnique();

            entity.Property(p => p.Sku)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(p => p.Sku)
                .IsUnique();

            entity.Property(p => p.Description)
                .HasMaxLength(1000);

            // Product -> SubCategory (Category is accessed via SubCategory.Category)
            entity.HasOne(p => p.SubCategory)
                .WithMany(s => s.Products)
                .HasForeignKey(p => p.SubCategoryId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(c => c.NormalizedName)
                .IsRequired()
                .HasMaxLength(150)
                .HasDefaultValue(string.Empty);

            entity.Property(c => c.Description)
                .HasMaxLength(1000);

            entity.HasIndex(c => c.NormalizedName)
                .HasDatabaseName("IX_Categories_NormalizedName")
                .IsUnique();
        });

        // SubCategory
        modelBuilder.Entity<SubCategory>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(s => s.NormalizedName)
                .IsRequired()
                .HasMaxLength(150)
                .HasDefaultValue(string.Empty);

            entity.Property(s => s.Description)
                .HasMaxLength(1000);

            entity.HasOne(s => s.Category)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(s => s.CategoryId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(s => new { s.CategoryId, s.NormalizedName })
                .HasDatabaseName("IX_SubCategories_CategoryId_NormalizedName")
                .IsUnique();
        });

        // ProductPriceHistory (bound to StockLot -> PurchaseItem -> Purchase/Supplier & Product)
        modelBuilder.Entity<ProductPriceHistory>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_ProductPriceHistories_OldPurchasePrice_NonNegative", "\"OldPurchasePrice\" IS NULL OR \"OldPurchasePrice\" >= 0");
                t.HasCheckConstraint("CK_ProductPriceHistories_NewPurchasePrice_NonNegative", "\"NewPurchasePrice\" >= 0");
                t.HasCheckConstraint("CK_ProductPriceHistories_OldSalePrice_NonNegative", "\"OldSalePrice\" IS NULL OR \"OldSalePrice\" >= 0");
                t.HasCheckConstraint("CK_ProductPriceHistories_NewSalePrice_NonNegative", "\"NewSalePrice\" >= 0");
            });

            entity.HasKey(h => h.Id);

            entity.Property(h => h.OldPurchasePrice)
                .HasPrecision(18, 2);

            entity.Property(h => h.NewPurchasePrice)
                .HasPrecision(18, 2);

            entity.Property(h => h.OldSalePrice)
                .HasPrecision(18, 2);

            entity.Property(h => h.NewSalePrice)
                .HasPrecision(18, 2);

            entity.Property(h => h.Description)
                .HasMaxLength(1000);

            entity.HasOne(h => h.StockLot)
                .WithMany(l => l.PriceHistories)
                .HasForeignKey(h => h.StockLotId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Supplier
        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(s => s.NormalizedName)
                .IsRequired()
                .HasMaxLength(200)
                .HasDefaultValue(string.Empty);

            entity.HasIndex(s => s.NormalizedName)
                .HasDatabaseName("IX_Suppliers_NormalizedName")
                .IsUnique();

            entity.Property(s => s.Phone)
                .HasMaxLength(20);

            entity.Property(s => s.Address)
                .HasMaxLength(500);

            entity.Property(s => s.Description)
                .HasMaxLength(1000);
        });

        // Purchase
        modelBuilder.Entity<Purchase>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PurchaseNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(p => p.PurchaseNumber)
                .IsUnique();

            entity.Property(p => p.Status)
                .HasConversion<string>();

            entity.Property(p => p.Description)
                .HasMaxLength(1000);

            entity.HasOne(p => p.Supplier)
                .WithMany(s => s.Purchases)
                .HasForeignKey(p => p.SupplierId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // PurchaseItem
        modelBuilder.Entity<PurchaseItem>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PurchaseItems_Quantity_Positive", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_PurchaseItems_UnitBasePrice_NonNegative", "\"UnitBasePrice\" >= 0");
                t.HasCheckConstraint("CK_PurchaseItems_DiscountPercent_Range", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");
                t.HasCheckConstraint("CK_PurchaseItems_DiscountAmount_NonNegative", "\"DiscountAmount\" >= 0");
                t.HasCheckConstraint("CK_PurchaseItems_DiscountAmount_NotExceedBasePrice", "\"DiscountAmount\" <= \"UnitBasePrice\"");
                t.HasCheckConstraint("CK_PurchaseItems_PurchasePrice_NonNegative", "\"PurchasePrice\" >= 0");
                t.HasCheckConstraint("CK_PurchaseItems_SuggestedSalePrice_NonNegative", "\"SuggestedSalePrice\" >= 0");
                t.HasCheckConstraint("CK_PurchaseItems_Gift_ZeroPurchasePrice", "NOT \"IsGift\" OR \"PurchasePrice\" = 0");
            });

            entity.HasKey(pi => pi.Id);

            entity.Property(pi => pi.Quantity)
                .HasPrecision(18, 3);

            entity.Property(pi => pi.UnitBasePrice)
                .HasPrecision(18, 2);

            entity.Property(pi => pi.DiscountPercent)
                .HasPrecision(5, 2)
                .HasDefaultValue(0m);

            entity.Property(pi => pi.DiscountAmount)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m);

            entity.Property(pi => pi.PurchasePrice)
                .HasPrecision(18, 2);

            entity.Property(pi => pi.SuggestedSalePrice)
                .HasPrecision(18, 2);

            entity.Property(pi => pi.IsGift)
                .HasDefaultValue(false);

            entity.Property(pi => pi.Description)
                .HasMaxLength(1000);

            entity.HasOne(pi => pi.Purchase)
                .WithMany(p => p.PurchaseItems)
                .HasForeignKey(pi => pi.PurchaseId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(pi => pi.Product)
                .WithMany(p => p.PurchaseItems)
                .HasForeignKey(pi => pi.ProductId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // StockLot
        modelBuilder.Entity<StockLot>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_StockLots_InitialQuantity_Positive", "\"InitialQuantity\" > 0");
                t.HasCheckConstraint("CK_StockLots_RemainingQuantity_NonNegative", "\"RemainingQuantity\" >= 0");
                t.HasCheckConstraint("CK_StockLots_PurchasePrice_NonNegative", "\"PurchasePrice\" >= 0");
                t.HasCheckConstraint("CK_StockLots_SuggestedSalePrice_NonNegative", "\"SuggestedSalePrice\" >= 0");
            });

            entity.HasKey(l => l.Id);

            entity.Property(l => l.InitialQuantity)
                .HasPrecision(18, 3);

            entity.Property(l => l.RemainingQuantity)
                .HasPrecision(18, 3);

            entity.Property(l => l.PurchasePrice)
                .HasPrecision(18, 2);

            entity.Property(l => l.SuggestedSalePrice)
                .HasPrecision(18, 2);

            // 1-to-1 with PurchaseItem (unique FK ensures at most one StockLot per PurchaseItem)
            entity.HasOne(l => l.PurchaseItem)
                .WithOne(pi => pi.StockLot)
                .HasForeignKey<StockLot>(l => l.PurchaseItemId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(l => l.PurchaseItemId)
                .IsUnique();

            // Optimistic concurrency using PostgreSQL system column xmin
            entity.Property<uint>("xmin")
                .IsRowVersion();
        });

        // Sale
        modelBuilder.Entity<Sale>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.SaleNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(s => s.SaleNumber)
                .IsUnique();

            entity.Property(s => s.Description)
                .HasMaxLength(1000);

            entity.HasOne(s => s.Customer)
                .WithMany(c => c.Sales)
                .HasForeignKey(s => s.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Company)
                .WithMany(c => c.Sales)
                .HasForeignKey(s => s.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SaleItem
        modelBuilder.Entity<SaleItem>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SaleItems_Quantity_Positive", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_SaleItems_SuggestedSalePrice_NonNegative", "\"SuggestedSalePrice\" >= 0");
                t.HasCheckConstraint("CK_SaleItems_DiscountPercent_Range", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");
                t.HasCheckConstraint("CK_SaleItems_DiscountAmount_NonNegative", "\"DiscountAmount\" >= 0");
                t.HasCheckConstraint("CK_SaleItems_DiscountAmount_NotExceedSuggestedPrice", "\"DiscountAmount\" <= \"SuggestedSalePrice\"");
                t.HasCheckConstraint("CK_SaleItems_ActualSalePrice_NonNegative", "\"ActualSalePrice\" >= 0");
            });

            entity.HasKey(si => si.Id);

            entity.Property(si => si.Quantity)
                .HasPrecision(18, 3);

            entity.Property(si => si.SuggestedSalePrice)
                .HasPrecision(18, 2);

            entity.Property(si => si.DiscountPercent)
                .HasPrecision(5, 2)
                .HasDefaultValue(0m);

            entity.Property(si => si.DiscountAmount)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m);

            entity.Property(si => si.ActualSalePrice)
                .HasPrecision(18, 2);

            entity.Property(si => si.Description)
                .HasMaxLength(1000);

            entity.HasOne(si => si.Sale)
                .WithMany(s => s.SaleItems)
                .HasForeignKey(si => si.SaleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(si => si.Product)
                .WithMany(p => p.SaleItems)
                .HasForeignKey(si => si.ProductId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SaleItemAllocation
        modelBuilder.Entity<SaleItemAllocation>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SaleItemAllocations_Quantity_Positive", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_SaleItemAllocations_UnitPurchasePrice_NonNegative", "\"UnitPurchasePrice\" >= 0");
                t.HasCheckConstraint("CK_SaleItemAllocations_UnitSalePrice_NonNegative", "\"UnitSalePrice\" >= 0");
            });

            entity.HasKey(a => a.Id);

            entity.Property(a => a.Quantity)
                .HasPrecision(18, 3);

            entity.Property(a => a.UnitPurchasePrice)
                .HasPrecision(18, 2);

            entity.Property(a => a.UnitSalePrice)
                .HasPrecision(18, 2);

            entity.HasOne(a => a.SaleItem)
                .WithMany(si => si.Allocations)
                .HasForeignKey(a => a.SaleItemId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.StockLot)
                .WithMany(l => l.SaleItemAllocations)
                .HasForeignKey(a => a.StockLotId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SaleReturn
        modelBuilder.Entity<SaleReturn>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.ReturnNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(r => r.ReturnNumber)
                .IsUnique();

            entity.Property(r => r.Description)
                .HasMaxLength(1000);

            entity.HasOne(r => r.Sale)
                .WithMany(s => s.SaleReturns)
                .HasForeignKey(r => r.SaleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SaleReturnItem
        modelBuilder.Entity<SaleReturnItem>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SaleReturnItems_Quantity_Positive", "\"Quantity\" > 0");
            });

            entity.HasKey(ri => ri.Id);

            entity.Property(ri => ri.Quantity)
                .HasPrecision(18, 3);

            entity.Property(ri => ri.Description)
                .HasMaxLength(1000);

            entity.HasOne(ri => ri.SaleReturn)
                .WithMany(r => r.SaleReturnItems)
                .HasForeignKey(ri => ri.SaleReturnId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ri => ri.SaleItemAllocation)
                .WithMany(a => a.SaleReturnItems)
                .HasForeignKey(ri => ri.SaleItemAllocationId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // StockMovement
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_StockMovements_Quantity_Positive", "\"Quantity\" > 0");
                t.HasCheckConstraint(
                    "CK_StockMovements_Source_Matches_MovementType",
                    "(" +
                    "(\"MovementType\" = 'PurchaseIn' AND \"PurchaseItemId\" IS NOT NULL AND \"SaleItemAllocationId\" IS NULL AND \"SaleReturnItemId\" IS NULL) OR " +
                    "(\"MovementType\" = 'SaleOut' AND \"PurchaseItemId\" IS NULL AND \"SaleItemAllocationId\" IS NOT NULL AND \"SaleReturnItemId\" IS NULL) OR " +
                    "(\"MovementType\" = 'ReturnIn' AND \"PurchaseItemId\" IS NULL AND \"SaleItemAllocationId\" IS NULL AND \"SaleReturnItemId\" IS NOT NULL) OR " +
                    "(\"MovementType\" IN ('AdjustmentIn', 'AdjustmentOut') AND \"PurchaseItemId\" IS NULL AND \"SaleItemAllocationId\" IS NULL AND \"SaleReturnItemId\" IS NULL)" +
                    ")");
            });

            entity.HasKey(m => m.Id);

            entity.Property(m => m.MovementType)
                .HasConversion<string>();

            entity.Property(m => m.Quantity)
                .HasPrecision(18, 3);

            entity.Property(m => m.Description)
                .HasMaxLength(1000);

            entity.HasOne(m => m.StockLot)
                .WithMany(l => l.StockMovements)
                .HasForeignKey(m => m.StockLotId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // Optional source relationships (validated by CK_StockMovements_Source_Matches_MovementType)
            entity.HasOne(m => m.PurchaseItem)
                .WithMany(pi => pi.StockMovements)
                .HasForeignKey(m => m.PurchaseItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.SaleItemAllocation)
                .WithMany(a => a.StockMovements)
                .HasForeignKey(m => m.SaleItemAllocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.SaleReturnItem)
                .WithMany(ri => ri.StockMovements)
                .HasForeignKey(m => m.SaleReturnItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Customer & Company
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(c => c.PhoneNumber)
                .HasMaxLength(20);

            entity.HasIndex(c => c.PhoneNumber)
                .HasDatabaseName("IX_Customers_PhoneNumber")
                .IsUnique()
                .HasFilter("\"PhoneNumber\" IS NOT NULL");

            entity.Property(c => c.Email)
                .HasMaxLength(150);

            entity.Property(c => c.Address)
                .HasMaxLength(500);

            entity.Property(c => c.IsActive)
                .HasDefaultValue(true);

            entity.HasOne(c => c.Company)
                .WithMany(c => c.Customers)
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(c => c.PhoneNumber)
                .HasMaxLength(20);

            entity.Property(c => c.Email)
                .HasMaxLength(150);

            entity.Property(c => c.Website)
                .HasMaxLength(200);

            entity.Property(c => c.Address)
                .HasMaxLength(500);

            entity.Property(c => c.NationalId)
                .HasMaxLength(20);

            entity.HasIndex(c => c.NationalId)
                .HasDatabaseName("IX_Companies_NationalId")
                .IsUnique()
                .HasFilter("\"NationalId\" IS NOT NULL");

            entity.Property(c => c.EconomicCode)
                .HasMaxLength(20);

            entity.HasIndex(c => c.EconomicCode)
                .HasDatabaseName("IX_Companies_EconomicCode")
                .IsUnique()
                .HasFilter("\"EconomicCode\" IS NOT NULL");

            entity.Property(c => c.RegistrationNumber)
                .HasMaxLength(30);

            entity.Property(c => c.IsActive)
                .HasDefaultValue(true);
        });

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(u => u.Username)
                .IsUnique();

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(u => u.Role)
                .HasConversion<string>();
        });
    }
}
