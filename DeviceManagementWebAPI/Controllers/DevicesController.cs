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
    public ActionResult<IReadOnlyCollection<DeviceResponse>> GetAll() =>
        Ok(deviceService.GetAll().Select(device => device.ToResponse()).ToArray());

    // Returns status details for one device selected through model binding.
    [HttpGet("{deviceName}")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public ActionResult<DeviceResponse> GetDeviceStatus(string deviceName)
    {
        var device = deviceService.GetDeviceStatus(deviceName);
        return device == null ? NotFound() : Ok(device.ToResponse());
    }

    // Creates a device from the JSON request body. DeviceValidator runs automatically
    // during model binding before this action is entered.
    [HttpPost]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public ActionResult<DeviceResponse> CreateDevice([FromBody] CreateDeviceRequest request)
    {
        var device = request.ToDomain();

        // Ask the service to save the device. The service returns false when another device
        // already has the same name, so the API can return a clear conflict response.
        if (!deviceService.CreateDevice(device))
        {
            return Conflict($"A device named '{device.DeviceName}' already exists.");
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
    public IActionResult EnterMaintenance(string deviceName) => deviceService.EnterMaintenance(deviceName) ? NoContent() : BadRequest("The device must exist and be online.");

    // Returns the selected device from maintenance to online operation.
    [HttpDelete("{deviceName}/maintenance")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public IActionResult ExitMaintenance(string deviceName) => deviceService.ExitMaintenance(deviceName) ? NoContent() : BadRequest("The device must exist and be in maintenance.");

    // Replaces the firmware version while the device is in maintenance mode.
    // FirmwareUpgradeRequestValidator runs automatically for the body model.
    [HttpPut("{deviceName}/firmware")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public IActionResult UpgradeFirmware(string deviceName, [FromBody] FirmwareUpgradeRequest request) => deviceService.UpgradeFirmware(deviceName, request.FirmwareVersion) ? NoContent() : BadRequest("The device must exist, be in maintenance, and receive a firmware version.");

    // Replaces the dummy configuration while the device is in maintenance mode.
    // DeviceConfigurationRequestValidator runs automatically for the body model.
    [HttpPut("{deviceName}/configuration")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public IActionResult Configure(string deviceName, [FromBody] DeviceConfigurationRequest request) => deviceService.Configure(deviceName, request.Configuration) ? NoContent() : BadRequest("The device must exist, be in maintenance, and receive configuration.");

    // Permanently removes the selected device from the in-memory inventory.
    [HttpDelete("{deviceName}")]
    [ServiceFilter(typeof(DeviceNameValidationActionFilter))]
    public IActionResult Decommission(string deviceName) => deviceService.Decommission(deviceName) ? NoContent() : NotFound();
}
