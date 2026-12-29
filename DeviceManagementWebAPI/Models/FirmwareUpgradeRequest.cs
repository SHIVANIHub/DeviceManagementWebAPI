namespace DeviceManagementWebAPI.Models;
// Represents the firmware version requested by a client.
public sealed class FirmwareUpgradeRequest
{
    // Stores the firmware version that should be installed.
    // string.Empty supplies a non-null default for the non-nullable property.
    // FirmwareUpgradeRequestValidator rejects it when the request is empty.
    public string FirmwareVersion { get; set; } = string.Empty;
}
