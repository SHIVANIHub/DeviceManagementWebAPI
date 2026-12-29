using DeviceManagementWebAPI.DTOContracts;

// Imports AbstractValidator and RuleFor for declaring fluent model-validation rules.
using FluentValidation;

namespace DeviceManagementWebAPI.Validators;

// Defines the input rules for firmware upgrade requests.
public sealed class FirmwareUpgradeRequestValidator : AbstractValidator<FirmwareUpgradeRequest>
{
    // Requires a non-empty firmware version within the supported length.
    public FirmwareUpgradeRequestValidator()
    {
        // Selects the firmware property and requires a bounded, non-empty version.
        // The model initializes missing input to string.Empty, and NotEmpty() rejects it.
        RuleFor(request => request.FirmwareVersion)
            .NotEmpty()
            .Length(1, 50);
    }
}
