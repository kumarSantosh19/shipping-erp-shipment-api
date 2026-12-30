namespace ShippingErp.Application.Interfaces;

public interface IShipmentNumberGenerator
{
    Task<string> GenerateAsync(CancellationToken cancellationToken);
}
