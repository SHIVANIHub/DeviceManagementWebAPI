namespace DeviceManagementWebAPI.DTOContracts;

// Defines the client request for a firmware upgrade.
public sealed class FirmwareUpgradeRequest
{
    // Specifies the firmware version to install while the device is in maintenance.
    public string FirmwareVersion { get; set; } = string.Empty;
}
