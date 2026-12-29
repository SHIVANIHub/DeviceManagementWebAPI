using DeviceManagementWebAPI.Models;
using DeviceManagementWebAPI.Validators;
using FluentValidation;
using Xunit;

namespace DeviceManagementWebAPI.Tests;

// Verifies that invalid request values are rejected before business logic runs.
public sealed class ValidationTests
{
    // Confirms that a complete device request satisfies all device creation rules.
    [Fact]
    public void DeviceValidator_AcceptsValidDevice()
    {
        // Arrange: create a device with valid values for every required property.
        var device = new Device
        {
            DeviceName = "Switch-901",
            DeviceType = DeviceManagementWebAPI.Models.DeviceType.Switch,
            Sku = "Cisco",
            FirmwareVersion = "17.9.4"
        };

        // Act: run the device through the same validator used by the application.
        var result = new DeviceValidator().Validate(device);

        // Assert: no validation errors should be returned for a valid device.
        Assert.True(result.IsValid);
    }

    // Confirms that missing required values, an invalid name format, and an invalid
    // device type are reported by the validator.
    [Fact]
    public void DeviceValidator_RejectsMissingAndInvalidValues()
    {
        // Arrange: provide an invalid device name, an undefined device type, and omit
        // the required SKU and firmware version values.
        var device = new Device
        {
            DeviceName = "InvalidDeviceName",
            DeviceType = (DeviceType)99
        };

        // Act: validate the incomplete and invalid device.
        var result = new DeviceValidator().Validate(device);

        // Assert: the device is rejected and an error exists for each invalid property.
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Device.DeviceName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Device.Sku));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Device.FirmwareVersion));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Device.DeviceType));
    }

    // Confirms that firmware and configuration request validators reject requests
    // that do not contain the required values.
    [Fact]
    public void RequestValidators_RejectBlankValues()
    {
        // Arrange and act: create empty requests and validate them. The parameterless
        // constructors leave their required content properties blank.
        var firmwareResult = new FirmwareUpgradeRequestValidator()
            .Validate(new FirmwareUpgradeRequest());
        var configurationResult = new DeviceConfigurationRequestValidator()
            .Validate(new DeviceConfigurationRequest());

        // Assert: both validators report validation errors for the blank requests.
        Assert.False(firmwareResult.IsValid);
        Assert.False(configurationResult.IsValid);
    }
}
