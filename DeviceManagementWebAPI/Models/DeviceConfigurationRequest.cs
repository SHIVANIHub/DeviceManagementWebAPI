namespace DeviceManagementWebAPI.Models;
// Represents the dummy configuration submitted for a device.
public sealed class DeviceConfigurationRequest
{
    // Stores the configuration text to apply to the device.
    // string.Empty supplies a non-null default for the non-nullable property.
    // DeviceConfigurationRequestValidator rejects it when the request is empty.
    public string Configuration { get; set; } = string.Empty;
}
