namespace DeviceManagementWebAPI.Models;

// Defines the types of infrastructure devices managed by the API.
public enum DeviceType
{
    // Represents a network switch.
    Switch,

    // Represents a network router.
    Router,

    // Represents a console server.
    ConsoleServer,

    // Represents another supported data-centre device.
    Other
}
