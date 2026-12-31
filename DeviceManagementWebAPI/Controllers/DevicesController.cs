using DeviceManagementWebAPI.Filters;
//using DeviceManagementWebAPI.Models;
using DeviceManagementWebAPI.DTOContracts;
using DeviceManagementWebAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace DeviceManagementWebAPI.Controllers;

// Exposes HTTP endpoints for the device inventory and lifecycle operations.
[ApiController]
// Enables automatic model-state responses when FluentValidation adds request failures.
[Route("api/devices")]
[ServiceFilter(typeof(AuditActionFilter))]
//Constructor Injection: provides the controller with a reference to the device service, which contains the business logic for managing devices.
public sealed class DevicesController(IDeviceService deviceService) : ControllerBase
{
    // Returns every seeded(hardcoded) or newly created device.
    [HttpGet]
    /* without DTO:
     * public ActionResult<IReadOnlyCollection<Device>> GetAll() => Ok(deviceService.GetAll());
     */
    // with DTO: DeviceResponse is a DTO that represents the device data to be returned to the client. The ToResponse() method is used to convert each Device object to a DeviceResponse object before returning it in the response.
    //wherever "DeviceResponse" class is used in this file, it is a DTO that is being replaced with the domain model "Device" class. 
    [ProducesResponseType(typeof(IReadOnlyCollection<DeviceResponse>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<DeviceResponse>> GetAll() =>
        Ok(deviceService.GetAll().Select(device => device.ToResponse()).ToArray());

    // Returns status details for one device selected through model binding.
    [HttpGet("{deviceName}")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<DeviceResponse> GetDeviceStatus(string deviceName)
    {
        // Query through the service so the controller remains responsible only for HTTP behavior.
        var device = deviceService.GetDeviceStatus(deviceName);
        if (device == null)
        {
            return NotFound(CreateProblem(
                StatusCodes.Status404NotFound,
                "Device not found.",
                $"No device named '{deviceName}' exists.",
                "https://tools.ietf.org/html/rfc7807#not-found"));
        }

        return Ok(device.ToResponse());
    }

    // Creates a device from the JSON request body. FluentValidation runs automatically
    // during model binding, while the action filter separately validates the route name.
    // ProducesResponseType metadata tells OpenAPI which response body and status each outcome uses.
    [HttpPost]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<DeviceResponse> CreateDevice([FromBody] CreateDeviceRequest request)
    {
        var device = request.ToDomain();

        // Ask the service to save the device. The service returns false when another device
        // already has the same name, so the API can return a clear conflict response.
        // The false result represents an already-existing resource rather than an internal server failure.
        if (!deviceService.CreateDevice(device))
        {
            return Conflict(CreateProblem(
                StatusCodes.Status409Conflict,
                "Device already exists.",
                $"A device named '{device.DeviceName}' already exists.",
                "https://tools.ietf.org/html/rfc7807#conflict"));
        }

        // Return HTTP 201 Created because the device was saved successfully.
        // nameof(GetDeviceStatus) identifies the endpoint that can later retrieve this device.
        // The anonymous object supplies the deviceName value for that endpoint's URL.
        // The final device argument places the newly created device in the response body.
        return CreatedAtAction(nameof(GetDeviceStatus), new { deviceName = device.DeviceName }, device.ToResponse());
    }

    // Places the selected device into maintenance mode.
    [HttpPost("{deviceName}/maintenance")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult EnterMaintenance(string deviceName)
    {
        if (deviceService.EnterMaintenance(deviceName))
        {
            return NoContent();
        }

        return BadRequest(CreateProblem(
            StatusCodes.Status400BadRequest,
            "The device cannot enter maintenance.",
            "The device must exist and be online.",
            "https://tools.ietf.org/html/rfc7807#invalid-state"));
    }

    // Returns the selected device from maintenance to online operation.
    [HttpDelete("{deviceName}/maintenance")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult ExitMaintenance(string deviceName)
    {
        if (deviceService.ExitMaintenance(deviceName))
        {
            return NoContent();
        }

        return BadRequest(CreateProblem(
            StatusCodes.Status400BadRequest,
            "The device cannot leave maintenance.",
            "The device must exist and be in maintenance.",
            "https://tools.ietf.org/html/rfc7807#invalid-state"));
    }

    // Replaces the firmware version while the device is in maintenance mode.
    // FirmwareUpgradeRequestValidator runs automatically for the body model.
    [HttpPut("{deviceName}/firmware")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult UpgradeFirmware(string deviceName, [FromBody] FirmwareUpgradeRequest request)
    {
        if (deviceService.UpgradeFirmware(deviceName, request.FirmwareVersion))
        {
            return NoContent();
        }

        return BadRequest(CreateProblem(
            StatusCodes.Status400BadRequest,
            "Firmware cannot be upgraded.",
            "The device must exist, be in maintenance, and receive a firmware version.",
            "https://tools.ietf.org/html/rfc7807#invalid-state"));
    }

    // Replaces the dummy configuration while the device is in maintenance mode.
    // DeviceConfigurationRequestValidator runs automatically for the body model.
    [HttpPut("{deviceName}/configuration")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult Configure(string deviceName, [FromBody] DeviceConfigurationRequest request)
    {
        if (deviceService.Configure(deviceName, request.Configuration))
        {
            return NoContent();
        }

        return BadRequest(CreateProblem(
            StatusCodes.Status400BadRequest,
            "Configuration cannot be applied.",
            "The device must exist, be in maintenance, and receive configuration.",
            "https://tools.ietf.org/html/rfc7807#invalid-state"));
    }

    // Permanently removes the selected device from the in-memory inventory.
    [HttpDelete("{deviceName}")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult Decommission(string deviceName)
    {
        if (deviceService.Decommission(deviceName))
        {
            return NoContent();
        }

        return NotFound(CreateProblem(
            StatusCodes.Status404NotFound,
            "Device not found.",
            $"No device named '{deviceName}' exists.",
            "https://tools.ietf.org/html/rfc7807#not-found"));
    }

    // Creates one shared RFC 7807 response shape for controller-level business failures.
    // The status identifies the HTTP outcome, while title and detail give short and specific explanations.
    // The type is a stable URI category and instance identifies the request path that produced the problem.
    private ProblemDetails CreateProblem(int status, string title, string detail, string type)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = type,
            Instance = HttpContext.Request.Path
        };
    }
}
