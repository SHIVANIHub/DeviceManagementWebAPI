using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.DTOContracts;

// Defines the client-owned fields accepted when a device is created.
public sealed class CreateDeviceRequest
{
    // Identifies the device and becomes the resource key after creation.
    public string DeviceName { get; set; } = string.Empty;

    // Identifies the infrastructure role selected by the client.
    public DeviceType DeviceType { get; set; }

    // Identifies the manufacturer or stock keeping unit supplied by the client.
    public string Sku { get; set; } = string.Empty;

    // Specifies the firmware version installed when the device is created.
    public string FirmwareVersion { get; set; } = string.Empty;
}
