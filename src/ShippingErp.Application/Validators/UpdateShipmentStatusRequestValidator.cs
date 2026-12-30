using FluentValidation;
using ShippingErp.Application.DTOs;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Application.Validators;

public sealed class UpdateShipmentStatusRequestValidator : AbstractValidator<UpdateShipmentStatusRequest>
{
    public UpdateShipmentStatusRequestValidator()
    {
        RuleFor(x => x.NewStatus)
            .IsInEnum()
            .WithMessage("NewStatus must be a valid shipment status.");

        RuleFor(x => x.ChangedByEmployeeId)
            .NotEmpty()
            .MaximumLength(Shipment.MaxIdentifierLength);

        RuleFor(x => x.Remarks)
            .MaximumLength(Shipment.MaxRemarksLength)
            .When(x => x.Remarks is not null);
    }
}
