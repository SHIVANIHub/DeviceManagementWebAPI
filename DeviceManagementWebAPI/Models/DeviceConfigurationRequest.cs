namespace DeviceManagementWebAPI.Models;
using System.ComponentModel.DataAnnotations;

// Represents the dummy configuration submitted for a device.
public sealed class DeviceConfigurationRequest
{
    // Stores the configuration text to apply to the device.
    [Required]
    [StringLength(10_000, MinimumLength = 1)]
    public required string Configuration { get; set; }
}
