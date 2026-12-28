namespace DeviceManagementWebAPI.Models;

// Represents the firmware version requested by a client.
public sealed class FirmwareUpgradeRequest
{
    // Stores the firmware version that should be installed.
    public required string FirmwareVersion { get; set; }
}
