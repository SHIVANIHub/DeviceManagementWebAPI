using DeviceManagementWebAPI.Models;
using DeviceManagementWebAPI.Storage;

namespace DeviceManagementWebAPI.Services;

// Implements device lifecycle rules over the in-memory inventory.
public sealed class DeviceService(IDeviceStore store, ILogger<DeviceService> logger) : IDeviceService
{
    // Returns all devices from the inventory store.
    public IReadOnlyCollection<Device> GetAll() => store.GetAll();

    // Returns the requested device status from the inventory store.
    public Device? GetDeviceStatus(string deviceName) => store.Get(deviceName);

    // Adds a device after ensuring its required values are present.
    public bool CreateDevice(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        return store.TryAdd(device);
    }

    // Switches an online device into maintenance mode.
    public bool EnterMaintenance(string deviceName)
    {
        var device = store.Get(deviceName);
        if (device is null || device.State != DeviceState.Online)
        {
            return false;
        }

        logger.LogInformation("Putting device {DeviceName} into maintenance mode", deviceName);
        return store.TryUpdate(deviceName, item =>
        {
            item.State = DeviceState.InMaintenance;
            item.MaintenanceMode = true;
        });
    }

    // Switches a device in maintenance back to the online state.
    public bool ExitMaintenance(string deviceName)
    {
        var device = store.Get(deviceName);
        if (device is null || device.State != DeviceState.InMaintenance)
        {
            return false;
        }

        logger.LogInformation("Returning device {DeviceName} online", deviceName);
        return store.TryUpdate(deviceName, item =>
        {
            item.State = DeviceState.Online;
            item.MaintenanceMode = false;
        });
    }

    // Updates firmware only when the device is already in maintenance mode.
    public bool UpgradeFirmware(string deviceName, string firmwareVersion)
    {
        var device = store.Get(deviceName);
        if (device is null || device.State != DeviceState.InMaintenance || string.IsNullOrWhiteSpace(firmwareVersion))
        {
            return false;
        }

        logger.LogInformation("Upgrading firmware for device {DeviceName} to {FirmwareVersion}", deviceName, firmwareVersion);
        return store.TryUpdate(deviceName, item => item.FirmwareVersion = firmwareVersion);
    }

    // Applies dummy configuration only when the device is in maintenance mode.
    public bool Configure(string deviceName, string configuration)
    {
        var device = store.Get(deviceName);
        if (device is null || device.State != DeviceState.InMaintenance || string.IsNullOrWhiteSpace(configuration))
        {
            return false;
        }

        logger.LogInformation("Applying configuration to device {DeviceName}", deviceName);
        return store.TryUpdate(deviceName, item => item.Configuration = configuration);
    }

    // Removes a device from the inventory permanently for the lifetime of this process.
    public bool Decommission(string deviceName)
    {
        logger.LogInformation("Decommissioning device {DeviceName}", deviceName);
        return store.TryRemove(deviceName);
    }
}
