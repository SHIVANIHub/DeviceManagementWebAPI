using DeviceManagementWebAPI.DTOContracts;
using DeviceManagementWebAPI.DTOContracts;
using FluentValidation;

namespace DeviceManagementWebAPI.Validators;

// Defines validation rules for the public device creation contract.
public sealed class CreateDeviceRequestValidator : AbstractValidator<CreateDeviceRequest>
{
    // Builds the rules that must pass before a creation request reaches the service layer.
    public CreateDeviceRequestValidator()
    {
        // Requires a bounded name in the API's Word-123 format.
        RuleFor(request => request.DeviceName)
            .NotEmpty()
            .Length(3, 50)
            .Matches("^[A-Za-z]+-\\d{3}$")
            .WithMessage("DeviceName must use the format Word-123.");

        // Rejects values that are not defined by the device-type enum.
        RuleFor(request => request.DeviceType)
            .IsInEnum();

        // Requires a usable stock keeping unit value within the supported length.
        RuleFor(request => request.Sku)
            .NotEmpty()
            .Length(2, 100);

        // Requires a non-empty firmware version within the supported length.
        RuleFor(request => request.FirmwareVersion)
            .NotEmpty()
            .Length(1, 50);
    }
}
