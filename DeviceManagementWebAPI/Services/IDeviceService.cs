using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.Services;

// Defines business operations for managing the device inventory.
public interface IDeviceService
{
    // Returns all devices currently held in inventory.
    IReadOnlyCollection<Device> GetAll();

    // Returns one device by its unique name.
    Device? GetDeviceStatus(string deviceName);

    // Creates a new device when its name is unique.
    bool CreateDevice(Device device);

    // Places an online device into maintenance mode.
    bool EnterMaintenance(string deviceName);

    // Returns a device from maintenance to the online state.
    bool ExitMaintenance(string deviceName);

    // Updates firmware for a device that is in maintenance mode.
    bool UpgradeFirmware(string deviceName, string firmwareVersion);

    // Applies dummy configuration to a device that is in maintenance mode.
    bool Configure(string deviceName, string configuration);

    // Removes a device from inventory.
    bool Decommission(string deviceName);
}
