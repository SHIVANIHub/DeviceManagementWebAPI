# DeviceManagement Web API

A .NET 9 ASP.NET Core Web API for managing data-centre devices such as switches, routers, and console servers.

## Current scope

- In-memory inventory seeded with eight devices
- Device lookup and inventory listing
- Device creation and decommissioning
- Maintenance mode transitions
- Firmware upgrades using dummy version values
- Dummy device configuration
- Dependency injection, model binding, attribute routing, middleware, action filters, and structured logging

The inventory is process-local and resets whenever the application restarts.

## Why the store uses `TryAdd`, `TryUpdate`, and clones

The `Try` methods communicate that an operation may not succeed as part of normal application behavior:

- `TryAdd` returns `false` when a device name already exists instead of throwing an exception. A duplicate name is an expected client conflict, not a server failure.
- `TryUpdate` returns `false` when the device does not exist. It also combines the lookup and update while the store lock is held, preventing another request from changing the inventory between those two steps.
- `TryRemove` uses the same pattern for a missing device. `Dictionary.Remove` already returns `false` when there is no matching key.

The store saves a clone of a device rather than the exact object received by the controller. Think of the store as a library and each `Device` object as a catalogue record: the store keeps its official record and gives callers photocopies. If it stored the caller's exact object, later code could still hold that reference and change the inventory directly, bypassing the service rules and synchronization. Cloning keeps the stored record private; controlled operations such as `TryUpdate` are used to change it.

## Run locally

From the project directory:

```powershell
dotnet run
```

The development launch profiles expose HTTP on `http://localhost:5287` and HTTPS on `https://localhost:7280`.

OpenAPI is available in development through the configured ASP.NET Core OpenAPI endpoint.

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/devices` | List all devices |
| GET | `/api/devices/{deviceName}` | Get device status |
| POST | `/api/devices` | Create a device |
| POST | `/api/devices/{deviceName}/maintenance` | Enter maintenance mode |
| DELETE | `/api/devices/{deviceName}/maintenance` | Return a device online |
| PUT | `/api/devices/{deviceName}/firmware` | Upgrade firmware while in maintenance |
| PUT | `/api/devices/{deviceName}/configuration` | Apply dummy configuration while in maintenance |
| DELETE | `/api/devices/{deviceName}` | Decommission a device |

Firmware and configuration operations require the device to be in maintenance mode. Use the maintenance endpoint before those operations, then use the maintenance `DELETE` endpoint to return the device online.

## Example requests

Enter maintenance:

```http
POST /api/devices/Switch-101/maintenance
```

Upgrade firmware:

```http
PUT /api/devices/Switch-101/firmware
Content-Type: application/json

{"firmwareVersion":"17.10.1"}
```

Apply dummy configuration:

```http
PUT /api/devices/Switch-101/configuration
Content-Type: application/json

{"configuration":"hostname Switch-101; interface vlan 10; description management"}
```

<img width="1917" height="1077" alt="image" src="https://github.com/user-attachments/assets/8c9fe83c-01b7-41d6-a936-31cb99a04f4a" />


## Structure

- `Models` contains the device model, enums, and request-binding models.
- `Storage` contains the thread-safe in-memory inventory.
- `Services` contains business rules and the service contract.
- `Controllers` contains the HTTP API.
- `Middleware` contains request timing and logging middleware.
- `Filters` contains the controller action audit filter.

## Future phases

Validation, DTO separation, global exception handling, JWT authentication, Asynchronous programming, EF Core persistence, migrations, and automated tests can be added without changing the public intent of the service layer.
