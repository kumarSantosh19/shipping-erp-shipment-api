using FluentValidation;
using ShippingErp.Application.DTOs;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Application.Validators;

public sealed class CreateShipmentRequestValidator : AbstractValidator<CreateShipmentRequest>
{
    public CreateShipmentRequestValidator()
    {
        RuleFor(x => x.ShipmentNumber)
            .MaximumLength(Shipment.MaxShipmentNumberLength)
            .When(x => !string.IsNullOrWhiteSpace(x.ShipmentNumber));

        RuleFor(x => x.CustomerName)
            .NotEmpty()
            .MaximumLength(Shipment.MaxCustomerNameLength);

        RuleFor(x => x.Origin)
            .NotEmpty()
            .MaximumLength(Shipment.MaxLocationLength);

        RuleFor(x => x.Destination)
            .NotEmpty()
            .MaximumLength(Shipment.MaxLocationLength);

        RuleFor(x => x.Mode)
            .IsInEnum()
            .WithMessage("Mode must be one of: Air, Sea, Road, Rail.");

        RuleFor(x => x.EstimatedRevenue)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Estimated revenue cannot be negative.");

        RuleFor(x => x.EstimatedCost)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Estimated cost cannot be negative.");

        RuleFor(x => x.BranchId)
            .NotEmpty()
            .MaximumLength(Shipment.MaxIdentifierLength);

        RuleFor(x => x.AssignedEmployeeId)
            .NotEmpty()
            .MaximumLength(Shipment.MaxIdentifierLength);

        RuleFor(x => x.ExpectedArrivalDate)
            .GreaterThan(x => x.ExpectedDepartureDate)
            .WithMessage("Expected arrival date must be later than expected departure date.");
    }
}
