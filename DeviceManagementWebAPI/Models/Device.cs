namespace DeviceManagementWebAPI.Models;
using System.ComponentModel.DataAnnotations;

// Represents a device held in the data-centre inventory.
public sealed class Device
{
    // Stores the unique device name used in routes and inventory lookups.
    [Required]
    [StringLength(50, MinimumLength = 3)]       //Data Annotations (Model Validation):  attributes placed directly on model properties; built into ASP.NET Core.
    public required string DeviceName { get; set; }

    // Stores the infrastructure role of the device.
    [EnumDataType(typeof(DeviceType))]
    public DeviceType DeviceType { get; set; }

    // Stores the manufacturer or stock keeping unit value.
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public required string Sku { get; set; }

    // Stores the currently installed firmware version.
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public required string FirmwareVersion { get; set; }

    // Stores whether the device is online or undergoing maintenance.
    public DeviceState State { get; set; }

    // Indicates whether maintenance operations are currently enabled.
    public bool MaintenanceMode { get; set; }

    // Stores the dummy configuration applied to the device.
    public string? Configuration { get; set; }
}
