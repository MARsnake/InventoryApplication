using InventoryApplication.Infrastructure.Data;
using InventoryApplication.Infrastructure.Data.Backfills;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<ProductNormalizedNameBackfillService>();

        return services;
    }
}
