using DeviceManagementWebAPI;
using DeviceManagementWebAPI.Models;
using DeviceManagementWebAPI.Services;
using DeviceManagementWebAPI.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DeviceManagementWebAPI.Tests;

// Verifies inventory isolation and the device lifecycle rules independently of HTTP concerns.
public sealed class DeviceStoreAndServiceTests
{
    // The store must return copies of devices rather than references to its internal records.
    // This prevents callers from changing stored inventory by modifying a returned object.
    [Fact]
    public void Store_ReturnsClonesAndPreservesStoredValues()
    {
        // Arrange: create the in-memory store containing the seeded device.
        var store = new InMemoryDeviceStore();

        // Act: retrieve the device and modify the returned object outside the store.
        // Get the seeded device from the store. The result can be null if the device is not found.
        var device = store.Get("Switch-101");

        // Confirm that the device exists before using it.
        Assert.NotNull(device);

        // The ! operator tells the compiler that device is not null after the assertion.
        // Change the returned object to check whether the store's internal record is protected.
        device!.FirmwareVersion = "changed-outside-store";

        // Retrieve the same device again. This should produce a new snapshot of the stored data.
        var storedDevice = store.Get("Switch-101");

        // Confirm that the device was found and that changing the first result did not change
        // the value held by the store. This proves that Get returns a copy rather than the
        // store's original object.
        Assert.NotNull(storedDevice);
        Assert.Equal("17.9.4", storedDevice!.FirmwareVersion);
    }

    // A device name identifies a unique inventory record. Adding another device with the
    // same name must fail and must not overwrite the device that was already stored.
    [Fact]
    public void Store_RejectsDuplicateDeviceNames()
    {
        // Arrange: create a device whose name matches an existing seeded device.
        var store = new InMemoryDeviceStore();
        var duplicate = new Device
        {
            DeviceName = "Switch-101",
            DeviceType = DeviceType.Switch,
            Sku = "Other",
            FirmwareVersion = "1.0"
        };

        // Act: attempt to add the duplicate device.
        var added = store.TryAdd(duplicate);

        // Assert: the add is rejected and the original SKU remains unchanged.
        Assert.False(added);
        Assert.Equal("Cisco", store.Get("Switch-101")!.Sku);
    }

    // Firmware and configuration changes are maintenance operations. They must be rejected
    // while a device is online and allowed only between entering and leaving maintenance mode.
    [Fact]
    public void Service_RequiresMaintenanceForFirmwareAndConfiguration()
    {
        // Arrange: create the service with a fresh in-memory store.
        var service = CreateService();

        // Assert: both maintenance operations fail while the device is online.
        Assert.False(service.UpgradeFirmware("Switch-101", "17.9.5"));
        Assert.False(service.Configure("Switch-101", "enabled=true"));

        // Act: enter maintenance, perform both updates, and leave maintenance.
        Assert.True(service.EnterMaintenance("Switch-101"));
        Assert.True(service.UpgradeFirmware("Switch-101", "17.9.5"));
        Assert.True(service.Configure("Switch-101", "enabled=true"));
        Assert.True(service.ExitMaintenance("Switch-101"));

        // Assert: the updates were persisted and the device returned online.
        var device = service.GetDeviceStatus("Switch-101");
        Assert.NotNull(device);
        Assert.Equal("17.9.5", device!.FirmwareVersion);
        Assert.Equal("enabled=true", device.Configuration);
        Assert.Equal(DeviceState.Online, device.State);
    }

    // Service operations use false to report expected business failures: duplicate creation
    // and operations targeting a device that does not exist.
    [Fact]
    public void Service_ReturnsFalseForDuplicateAndMissingDevices()
    {
        // Arrange: create the service and a device with the name of an existing device.
        var service = CreateService();
        var device = new Device
        {
            DeviceName = "Switch-101",
            DeviceType = DeviceType.Switch,
            Sku = "Cisco",
            FirmwareVersion = "17.9.4"
        };

        // Act and assert: duplicate creation and decommissioning a missing device both fail.
        Assert.False(service.CreateDevice(device));
        Assert.False(service.Decommission("Switch-999"));
    }

    // Creates the service using the same store and logger dependencies configured by DI.
    private static DeviceService CreateService() =>
        new(new InMemoryDeviceStore(), NullLogger<DeviceService>.Instance);
}
