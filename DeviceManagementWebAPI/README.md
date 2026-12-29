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

## Run tests

From the repository root, restore and run the automated unit and API integration tests:

```powershell
dotnet test .\DeviceManagementWebAPI.Tests\DeviceManagementWebAPI.Tests.csproj
```

The same test project runs automatically for pushes and pull requests through the GitHub Actions workflow in `.github/workflows/dotnet-test.yml`.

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

- `Models` contains the internal device model and enums.
- `DTOContracts` contains the request and response contracts used at the HTTP boundary.
- `Storage` contains the thread-safe in-memory inventory.
- `Services` contains business rules and the service contract.
- `Controllers` contains the HTTP API.
- `Middleware` contains request timing and logging middleware.
- `Filters` contains the controller action audit filter.

## Future phases

Global exception handling, JWT authentication, asynchronous programming, EF Core persistence, and migrations can be added without changing the public intent of the service layer.

## Fluent Validation (feature/model-validation_fluent-validation)

### What is FluentValidation?

FluentValidation is a .NET library for defining strongly typed validation rules in dedicated validator classes. It validates incoming models before controller actions execute and reports rule failures through ASP.NET Core model state. In this API, it is used to keep request validation such as required values, length limits, enum checks, and format rules separate from controllers, services, and model classes.

### FluentValidation compared with Data Annotations

Data Annotations use attributes such as `[Required]`, `[StringLength]`, and `[RegularExpression]` directly on model properties. They are convenient for simple, declarative rules, but they couple validation behavior to the model and can become difficult to maintain when rules are conditional, shared, or complex.

FluentValidation defines rules in separate `AbstractValidator<T>` classes using methods such as `RuleFor`, `NotEmpty`, `Length`, `Matches`, and `IsInEnum`. This keeps models focused on representing data, supports conditional and reusable rules more naturally, provides a fluent API for composing validation logic, and allows different validators for different use cases or request types. Data Annotations remain useful for small applications and simple model constraints, while FluentValidation is better suited to larger validation requirements and rules that should remain outside the model.

### Analogy: default value versus validation

Think of `string.Empty` as an empty form field, not as an approved answer. The model gives every non-nullable string field an empty starting box so the application does not receive an unexpected `null`. The validator is the receptionist checking the form: `NotEmpty()` sees the blank box and rejects the request, while `Length()`, `Matches()`, and other rules check whether the supplied value follows the required format. In other words, `= string.Empty` prevents an unsafe missing value, and FluentValidation decides whether the value is acceptable.

This branch adds FluentValidation for request-model validation. Validation is performed during ASP.NET Core model binding, before the controller action executes.

- The project references `FluentValidation.AspNetCore` version `11.3.1` in `DeviceManagementWebAPI.csproj`. This package provides the FluentValidation rules and ASP.NET Core integration.
- `Program.cs` calls `AddFluentValidationAutoValidation()`. This connects FluentValidation to ASP.NET Core model binding and adds validation failures to `ModelState`.
- `Program.cs` calls `AddValidatorsFromAssemblyContaining<CreateDeviceRequestValidator>()`. This scans the validator assembly and registers all discovered validators with dependency injection.
- `DevicesController` uses `[ApiController]`, so invalid model state produces an automatic HTTP 400 response before an action runs. Its request-body models are validated as follows:
  - `DeviceValidator` validates `Device` creation requests. It checks the device name is present, 3–50 characters, and matches `Word-123`; checks that `DeviceType` is a defined enum value; and bounds `Sku` and `FirmwareVersion`.
  - `FirmwareUpgradeRequestValidator` validates `FirmwareUpgradeRequest`, requiring a firmware version between 1 and 50 characters.
  - `DeviceConfigurationRequestValidator` validates `DeviceConfigurationRequest`, requiring configuration content between 1 and 10,000 characters.
- Each validator inherits from `AbstractValidator<T>` and uses `RuleFor` to associate a chain of rules with a model property. The validators are in the `Validators` directory so validation rules remain separate from the model classes and service logic.
