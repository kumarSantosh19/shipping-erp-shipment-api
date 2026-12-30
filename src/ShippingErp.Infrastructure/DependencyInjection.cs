using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShippingErp.Application.Interfaces;
using ShippingErp.Infrastructure.Persistence;
using ShippingErp.Infrastructure.Repositories;
using ShippingErp.Infrastructure.Services;

namespace ShippingErp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<ShippingErpDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<IShipmentNumberGenerator, ShipmentNumberGenerator>();

        return services;
    }
}
