using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.Storage;

// Defines thread-safe operations used by the device service to access inventory.
public interface IDeviceStore
{
    // Returns a snapshot of every device in the inventory.
    IReadOnlyCollection<Device> GetAll();

    // Returns a snapshot of a device when the name exists.
    Device? Get(string deviceName);

    // Adds a device when its name is not already present.
    bool TryAdd(Device device);

    // Applies an update to a device when its name exists.
    bool TryUpdate(string deviceName, Action<Device> update);

    // Removes a device when its name exists.
    bool TryRemove(string deviceName);
}
