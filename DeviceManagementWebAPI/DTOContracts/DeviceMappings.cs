using DeviceManagementWebAPI.Models;

namespace DeviceManagementWebAPI.DTOContracts;

// Converts between HTTP contracts and internal domain models at the API boundary.
public static class DeviceMappings
{
    // Converts client-owned creation fields into a domain device with server-managed defaults.
    public static Device ToDomain(this CreateDeviceRequest request) => new()
    {
        DeviceName = request.DeviceName,
        DeviceType = request.DeviceType,
        Sku = request.Sku,
        FirmwareVersion = request.FirmwareVersion,
        State = DeviceState.Online,
        MaintenanceMode = false,
        Configuration = null
    };

    // Converts internal device state into the stable response contract exposed over HTTP.
    public static DeviceResponse ToResponse(this Device device) => new()
    {
        DeviceName = device.DeviceName,
        DeviceType = device.DeviceType,
        Sku = device.Sku,
        FirmwareVersion = device.FirmwareVersion,
        State = device.State,
        MaintenanceMode = device.MaintenanceMode,
        Configuration = device.Configuration
    };
}
