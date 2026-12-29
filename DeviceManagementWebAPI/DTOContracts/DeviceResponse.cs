using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.DTOContracts;

// Defines the stable device representation returned by the HTTP API.
public sealed class DeviceResponse
{
    // Identifies the returned device resource.
    public string DeviceName { get; init; } = string.Empty;

    // Describes the infrastructure role of the returned device.
    public DeviceType DeviceType { get; init; }

    // Identifies the manufacturer or stock keeping unit.
    public string Sku { get; init; } = string.Empty;

    // Reports the firmware version currently stored for the device.
    public string FirmwareVersion { get; init; } = string.Empty;

    // Reports the current operational state managed by the server.
    public DeviceState State { get; init; }

    // Reports whether maintenance operations are currently enabled.
    public bool MaintenanceMode { get; init; }

    // Reports the configuration currently stored for the device, when present.
    public string? Configuration { get; init; }
}
