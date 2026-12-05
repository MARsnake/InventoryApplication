using InventoryApplication.Application.DependencyInjections;
using InventoryApplication.Infrastructure.Data;
using InventoryApplication.Infrastructure.Data.Backfills;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var backfill = scope.ServiceProvider.GetRequiredService<ProductNormalizedNameBackfillService>();
    await backfill.BackfillAsync();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
