using DeviceManagementWebAPI.DTOContracts;

// Imports AbstractValidator and RuleFor for declaring fluent model-validation rules.
using FluentValidation;

namespace DeviceManagementWebAPI.Validators;

// Defines the input rules for configuration update requests.
public sealed class DeviceConfigurationRequestValidator : AbstractValidator<DeviceConfigurationRequest>
{
    // Requires configuration content and prevents excessively large requests.
    public DeviceConfigurationRequestValidator()
    {
        // Selects the configuration property and requires bounded, non-empty content.
        // The model initializes missing input to string.Empty, and NotEmpty() rejects it.
        RuleFor(request => request.Configuration)
            .NotEmpty()
            .Length(1, 10_000);
    }
}
