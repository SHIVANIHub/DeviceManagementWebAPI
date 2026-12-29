using DeviceManagementWebAPI.Models;
// Imports AbstractValidator and RuleFor for declaring fluent model-validation rules.
using FluentValidation;

namespace DeviceManagementWebAPI.Validators;

// Defines the input rules for creating a device. FluentValidation keeps these rules outside the model.
public sealed class DeviceValidator : AbstractValidator<Device>
{
    // Builds the rules that must be satisfied before a device reaches the controller action.
    public DeviceValidator()
    {
        // Starts validation for DeviceName and requires a device name such as Switch-101.
        // A missing JSON value can leave the model property as string.Empty, so NotEmpty()
        // distinguishes the safe C# default from a valid device name.
        RuleFor(device => device.DeviceName)
            // Rejects missing values and limits the name to the supported length.
            .NotEmpty()
            .Length(3, 50)
            // Restricts the name to letters followed by a hyphen and exactly three digits.
            .Matches("^[A-Za-z]+-\\d{3}$")
            // Replaces the default pattern error with an API-specific message.
            .WithMessage("DeviceName must use the format Word-123.");

        // Starts validation for DeviceType and prevents values outside the enum.
        RuleFor(device => device.DeviceType)
            .IsInEnum();

        // Starts validation for Sku and requires a usable stock keeping unit value.
        // NotEmpty() rejects both null and the string.Empty initialization value.
        RuleFor(device => device.Sku)
            .NotEmpty()
            .Length(2, 100);

        // Starts validation for FirmwareVersion and requires the installed version.
        // NotEmpty() rejects the string.Empty initialization value before Length() checks it.
        RuleFor(device => device.FirmwareVersion)
            .NotEmpty()
            .Length(1, 50);
    }
}
