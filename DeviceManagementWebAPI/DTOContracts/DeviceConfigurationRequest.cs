namespace DeviceManagementWebAPI.DTOContracts;

// Defines the client request for replacing device configuration.
public sealed class DeviceConfigurationRequest
{
    // Contains the configuration text to apply while the device is in maintenance.
    public string Configuration { get; set; } = string.Empty;
}
