namespace DeviceManagementWebAPI.Models;
// Represents a device held in the data-centre inventory.
public sealed class Device
{
    // Stores the unique device name used in routes and inventory lookups.
    // string.Empty provides a non-null default for this required string property;
    // DeviceValidator still rejects the empty value when a request is validated.
    public string DeviceName { get; set; } = string.Empty;

    // Stores the infrastructure role of the device.
    public DeviceType DeviceType { get; set; }

    // Stores the manufacturer or stock keeping unit value.
    // string.Empty prevents the non-nullable property from starting as null;
    // DeviceValidator still requires a real SKU through NotEmpty().
    public string Sku { get; set; } = string.Empty;

    // Stores the currently installed firmware version.
    // string.Empty is only the safe initialization value; it is not a valid
    // firmware version and is rejected by DeviceValidator when necessary.
    public string FirmwareVersion { get; set; } = string.Empty;

    // Stores whether the device is online or undergoing maintenance.
    public DeviceState State { get; set; }

    // Indicates whether maintenance operations are currently enabled.
    public bool MaintenanceMode { get; set; }

    // Stores the dummy configuration applied to the device.
    public string? Configuration { get; set; }
}
