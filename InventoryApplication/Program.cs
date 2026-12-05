using InventoryApplication.Api.ExceptionHandling;
using InventoryApplication.Application.DependencyInjections;
using InventoryApplication.Infrastructure;
using InventoryApplication.Infrastructure.Data.Backfills;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// زمانی که بخش Razor Pages اضافه شد، در کنار AddControllers کافی است AddRazorPages نیز فعال شود.

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var backfill = scope.ServiceProvider.GetRequiredService<ProductNormalizedNameBackfillService>();
    await backfill.BackfillAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
