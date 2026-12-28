namespace DeviceManagementWebAPI.Models;

// Defines the operational states supported by a managed device.
public enum DeviceState
{
    // Indicates that the device is available for normal operation.
    Online,

    // Indicates that the device is being configured, upgraded, or inspected.
    InMaintenance
}
