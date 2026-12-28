namespace DeviceManagementWebAPI.Models;

// Represents the dummy configuration submitted for a device.
public sealed class DeviceConfigurationRequest
{
    // Stores the configuration text to apply to the device.
    public required string Configuration { get; set; }
}
