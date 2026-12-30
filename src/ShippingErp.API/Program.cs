using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ShippingErp.API.Middleware;
using ShippingErp.Application;
using ShippingErp.Infrastructure;
using ShippingErp.Infrastructure.Persistence;
using ShippingErp.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Shipping ERP - Shipment Management API",
        Version = "v1",
        Description = "Production-minded Shipment Management API built with .NET 10, Clean Architecture, and EF Core (SQL Server)."
    });
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Shipping ERP API v1");
    });

    // Optional development seeding when explicitly enabled in configuration.
    if (app.Configuration.GetValue<bool>("SeedSampleData"))
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShippingErpDbContext>();
        var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        await dbContext.Database.MigrateAsync();
        await ShipmentDataSeeder.SeedAsync(dbContext, timeProvider);
    }
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program;
