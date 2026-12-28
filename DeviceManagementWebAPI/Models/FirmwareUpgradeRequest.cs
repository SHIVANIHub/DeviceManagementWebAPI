namespace DeviceManagementWebAPI.Models;
using System.ComponentModel.DataAnnotations;

// Represents the firmware version requested by a client.
public sealed class FirmwareUpgradeRequest
{
    // Stores the firmware version that should be installed.
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public required string FirmwareVersion { get; set; }
}
