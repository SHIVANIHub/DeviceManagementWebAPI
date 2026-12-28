using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.Storage;

// Provides the first-phase in-memory inventory with seeded data for local development.
public sealed class InMemoryDeviceStore : IDeviceStore
{
    /*
     * ASP.NET Core can process multiple HTTP requests at the same time. For example, one request
     * may read a device while another request updates or deletes it (the same device). A normal
     * Dictionary is not safe for those overlapping operations, so every access to the dictionary
     * uses this object as a shared synchronization token.
     *
     * The lock keyword allows only one thread at a time to enter a lock(syncRoot) block. Other
     * threads wait briefly until the current operation finishes, which prevents partial reads,
     * conflicting writes, and collection-modified errors. The lock is held only around the
     * in-memory operation and is not held while doing slow external work (The callback runs while the lock is held. Therefore, it should only perform quick in-memory changes. It should not make database calls, network calls, or other slow operations while inside this method.)
     */
    private readonly object syncRoot = new();

    // Holds devices by their case-insensitive unique name.
    private readonly Dictionary<string, Device> devices = new(StringComparer.OrdinalIgnoreCase)
    {
        // Seeds representative switch inventory.
        ["Switch-101"] = new Device { DeviceName = "Switch-101", DeviceType = DeviceType.Switch, Sku = "Cisco", FirmwareVersion = "17.9.4", State = DeviceState.Online },
        ["Switch-102"] = new Device { DeviceName = "Switch-102", DeviceType = DeviceType.Switch, Sku = "Arista", FirmwareVersion = "4.31.2", State = DeviceState.Online },

        // Seeds representative router inventory.
        ["Router-201"] = new Device { DeviceName = "Router-201", DeviceType = DeviceType.Router, Sku = "Juniper", FirmwareVersion = "22.4R3", State = DeviceState.Online },
        ["Router-202"] = new Device { DeviceName = "Router-202", DeviceType = DeviceType.Router, Sku = "Cisco", FirmwareVersion = "17.6.5", State = DeviceState.InMaintenance, MaintenanceMode = true },

        // Seeds representative console server inventory.
        ["Console-301"] = new Device { DeviceName = "Console-301", DeviceType = DeviceType.ConsoleServer, Sku = "Opengear", FirmwareVersion = "5.6.0", State = DeviceState.Online },
        ["Console-302"] = new Device { DeviceName = "Console-302", DeviceType = DeviceType.ConsoleServer, Sku = "Lantronix", FirmwareVersion = "8.2.1", State = DeviceState.Online },

        // Seeds additional devices to demonstrate mixed inventory operations.
        ["Switch-103"] = new Device { DeviceName = "Switch-103", DeviceType = DeviceType.Switch, Sku = "Aruba", FirmwareVersion = "10.13.1", State = DeviceState.Online },
        ["Router-203"] = new Device { DeviceName = "Router-203", DeviceType = DeviceType.Router, Sku = "Arista", FirmwareVersion = "4.30.5", State = DeviceState.Online }
    };

    /*
     * Returns cloned snapshots so callers cannot change storage without using the service.
     * Select(Clone) applies the Clone method to each stored Device, producing a new Device object
     * for every item. ToArray then materializes that result while the dictionary is protected by
     * the lock. The caller receives a point-in-time snapshot, not references to the live objects
     * held by the dictionary, so changing a returned Device cannot silently change the inventory.
     *
     * An analogy is a library lending a photocopy of a catalogue page rather than the catalogue
     * itself. A reader can write notes on the photocopy without changing the library's catalogue.
     */
    public IReadOnlyCollection<Device> GetAll()
    {
        lock (syncRoot)
        {
            return devices.Values.Select(Clone).ToArray();
        }
    }

    /*
     * Finds a device by name and returns a cloned snapshot when found. Returning a clone is
     * important because Device is a mutable class: returning the stored instance would allow a
     * controller or service caller to modify the dictionary without going through TryUpdate.
     */
    public Device? Get(string deviceName)
    {
        //lock(): Only one thread can execute this block at a time.
        lock (syncRoot)
        {
            return devices.TryGetValue(deviceName, out var device) ? Clone(device) : null;
        }
    }

    /*
     * Adds a cloned device only when its name is unique. The lock makes the lookup-and-add
     * operation one indivisible operation, so two simultaneous create requests cannot both pass
     * a uniqueness check for the same device name.
     *
     * TryAdd is used instead of Dictionary.Add because a duplicate name is an expected API
     * outcome, not an exceptional application failure. TryAdd returns false without throwing,
     * allowing the service and controller to return a suitable conflict response. It also
     * combines the uniqueness check and the add operation, so they cannot be separated by another
     * request while the lock is held.
     */
    public bool TryAdd(Device device)
    {
        lock (syncRoot)
        {
            /*
             * Store a clone rather than the caller's object. The request body is an object owned by
             * the controller, so retaining that same reference would allow later code holding the
             * request object to change the inventory without using this store's lock or service
             * rules. This is like a bank storing its own verified account record instead of keeping
             * a customer's editable form as the official record.
             */
            return devices.TryAdd(device.DeviceName, Clone(device));
        }
    }

    /*
     * Updates the stored device atomically and keeps the caller isolated from storage. The update
     * callback runs while the lock is held, meaning another request cannot observe the device
     * halfway through a state change such as switching State and MaintenanceMode together.
     *
     * TryUpdate follows the same pattern as TryAdd: a missing device is a normal outcome that
     * returns false instead of causing an exception. Dictionary does not provide this exact
     * operation, so this store combines the lookup and update while holding the lock. A direct
     * indexer assignment could add a new item accidentally, and a separate Get followed by an
     * update would create a race between two concurrent requests.
     */
    public bool TryUpdate(string deviceName, Action<Device> update)
    {
        /*
         * Only one thread can execute this block at a time.
                For example:
                1.	Request A starts updating Router-201.
                2.	Request B also tries to update Router-201.
                3.	Request B waits until Request A leaves the lock block.
                4.	Request B then performs its update.
           This prevents two requests from changing the dictionary simultaneously.
         * */
        lock (syncRoot)
        {
            if (!devices.TryGetValue(deviceName, out var device))
            {
                return false;
            }

            update(device);
            return true;
        }
    }

    /*
     * Removes a device from the inventory when it exists. Dictionary.Remove already follows the
     * Try-style pattern by returning false when no matching key exists, rather than throwing for
     * an expected missing-device condition.
     */
    public bool TryRemove(string deviceName)
    {
        lock (syncRoot)
        {
            return devices.Remove(deviceName);
        }
    }

    /*
     * Creates a detached copy for safe reads and writes. This is a shallow copy of the scalar
     * properties used by Device; the current Configuration value is a string, which is immutable,
     * so sharing that value is safe. The new Device object itself is independent of the stored one.
     *
     * In short, the store keeps the original official record and gives callers photocopies. The
     * photocopies prevent accidental changes from bypassing the service layer, while TryUpdate is
     * the controlled operation used to change the official record.
     */
    private static Device Clone(Device device) => new()
    {
        DeviceName = device.DeviceName,
        DeviceType = device.DeviceType,
        Sku = device.Sku,
        FirmwareVersion = device.FirmwareVersion,
        State = device.State,
        MaintenanceMode = device.MaintenanceMode,
        Configuration = device.Configuration
    };

    /*
     * A simple house analogy helps explain shallow and deep copies.
     * 
     * Shallow Copy: You go to a hardware store and make a duplicate set of keys for your house.
     * You give one key to your roommate, and you keep the other. 
     * You and your roommate can now hold seperate keychains (two distinct out objects),
     * but both keys unlock the same house (the same in object).
     * Both of you can enter the same house,
     * but if one of you changes something inside (like painting a wall lavender),
     * the other will see that change because you're both in the same house.
     *
     * Deep Copy: An architect builds a brick-for-brick replica of your house on a completely different plot of land,
     * stocked with identical furniture, and hands you the keys. If you rent your new house to a tenant, and they paint
     * their living room neon green, your original house is unaffected because the two houses are separate.
     * This Clone method creates a new Device and copies its current
     * property values. Configuration is currently a string, and strings cannot be changed after
     * they are created, so sharing that value is safe.
     */
}
