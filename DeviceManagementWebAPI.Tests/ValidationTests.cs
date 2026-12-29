using DeviceManagementWebAPI.DTOContracts;
using DeviceManagementWebAPI.DTOContracts;
using DeviceManagementWebAPI.Models;
using DeviceManagementWebAPI.Validators;
using FluentValidation;
using Xunit;

namespace DeviceManagementWebAPI.Tests;

// Verifies that invalid request values are rejected before business logic runs.
public sealed class ValidationTests
{
    /*
     * Before DTOs were introduced, the domain model was used directly in controller actions. This allowed invalid values to reach the service layer, where they could cause exceptions or corrupt data.
     *  public void DeviceValidator_AcceptsValidDevice()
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
     * 
     */

    // Confirms that a complete device creation request satisfies all contract rules.
    [Fact]
    public void CreateDeviceRequestValidator_AcceptsValidRequest()
    {
        // Arrange: create a request with valid values for every client-owned property.
        var request = new CreateDeviceRequest
        {
            DeviceName = "Switch-901",
            DeviceType = DeviceManagementWebAPI.Models.DeviceType.Switch,
            Sku = "Cisco",
            FirmwareVersion = "17.9.4"
        };

        // Act: run the request through the same validator used by the application.
        var result = new CreateDeviceRequestValidator().Validate(request);

        // Assert: no validation errors should be returned for a valid request.
        Assert.True(result.IsValid);
    }

    // Confirms that missing required values, an invalid name format, and an invalid
    // device type are reported by the validator.
    [Fact]
    public void CreateDeviceRequestValidator_RejectsMissingAndInvalidValues()
    {
        // Arrange: provide an invalid device name, an undefined device type, and omit
        // the required SKU and firmware version values.
        var request = new CreateDeviceRequest
        {
            DeviceName = "InvalidDeviceName",
            DeviceType = (DeviceType)99
        };

        // Act: validate the incomplete and invalid request.
        var result = new CreateDeviceRequestValidator().Validate(request);

        // Assert: the request is rejected and an error exists for each invalid property.
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateDeviceRequest.DeviceName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateDeviceRequest.Sku));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateDeviceRequest.FirmwareVersion));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateDeviceRequest.DeviceType));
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
