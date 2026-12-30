using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShippingErp.Application.Interfaces;
using ShippingErp.Application.Services;
using ShippingErp.Application.Validators;

namespace ShippingErp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<CreateShipmentRequestValidator>();
        services.AddScoped<IShipmentService, ShipmentService>();

        return services;
    }
}
