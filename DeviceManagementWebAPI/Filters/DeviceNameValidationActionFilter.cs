using DeviceManagementWebAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.RegularExpressions;

namespace DeviceManagementWebAPI.Filters;

// An action filter is code that runs around a controller method.
// This Custom Action Filter checks the device name before the controller method is allowed to run.
// IActionFilter is an ASP.NET Core interface that gives us a before method and an after method.
public sealed class DeviceNameValidationActionFilter : IActionFilter
{
    // This pattern accepts names such as Switch-101, Router-201, and Console-301.
    // ^ means the name must start here, and $ means it must end here.
    // [A-Za-z]+ means one or more letters, - means a hyphen, and \d{3} means exactly three digits.
    private static readonly Regex DeviceNamePattern = new("^[A-Za-z]+-\\d{3}$", RegexOptions.CultureInvariant);

    // ASP.NET Core calls this method before the selected controller method runs.
    // The context contains information about the current HTTP request and controller method.
    public void OnActionExecuting(ActionExecutingContext context)
    {
        // ActionArguments contains the values that ASP.NET Core is passing to the controller method.
        // For example, it can contain deviceName = "Router-201" or device = a Device object.
        foreach (var argument in context.ActionArguments)
        {
            // The argument key is the parameter name written in the controller method.
            // This checks a deviceName received from a URL path or query string.
            // "is string deviceNameFromRoute" means: if the value is text, store that text in a
            // new variable called deviceNameFromRoute so the filter can validate it.
            if (argument.Key.Equals("deviceName", StringComparison.OrdinalIgnoreCase) && argument.Value is string deviceNameFromRoute)
            {
                // If the name is not in the required format, stop the controller method.
                if (!IsValid(deviceNameFromRoute))
                {
                    // Setting context.Result tells ASP.NET Core to return this response instead.
                    // The controller method will not run after this point.
                    context.Result = CreateBadRequest(deviceNameFromRoute);
                    return;
                }
            }

            // CreateDevice receives a complete Device object instead of a separate deviceName.
            // This checks the name inside that object before a new device is saved.
            if (argument.Value is Device device && !IsValid(device.DeviceName))
            {
                context.Result = CreateBadRequest(device.DeviceName);
                return;
            }
        }
    }

    // ASP.NET Core requires this second method because IActionFilter includes it.
    // This filter has no work to do after the controller method, so the method stays empty.
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    // Returns true when the name is not empty and follows the pattern above.
    private static bool IsValid(string? deviceName) =>
        !string.IsNullOrWhiteSpace(deviceName) && DeviceNamePattern.IsMatch(deviceName);

    /*
     * // Builds the 400 Bad Request response sent when the name is invalid.
    private static BadRequestObjectResult CreateBadRequest(string? deviceName) =>
        new(new
        {
            error = $"The device name '{deviceName}' is invalid.",
            expectedFormat = "Use alphabets (word), a hyphen, and exactly three numbers, for example Switch-101."
        });
     * 
     */

    // Builds the RFC 7807 400 response sent when the name is invalid.
    private static BadRequestObjectResult CreateBadRequest(string? deviceName)
    {
        // ModelStateDictionary supplies the standard errors collection used by ValidationProblemDetails.
        // One key is created for the route field so clients can associate the message with deviceName.
        ModelStateDictionary modelState = new ModelStateDictionary();
        modelState.AddModelError("deviceName", $"The device name '{deviceName}' is invalid. Use alphabets (word), a hyphen, and exactly three numbers, for example Switch-101.");

        // ValidationProblemDetails preserves the standard status/title/type/instance fields
        // and serializes each model-state entry inside the RFC 7807 errors object.
        ValidationProblemDetails problem = new ValidationProblemDetails(modelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "The request contains invalid values.",
            Type = "https://tools.ietf.org/html/rfc7807#validation",
            Instance = "/api/devices"
        };

        // Explicitly set the media type so clients and OpenAPI consumers receive Problem Details JSON.
        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" }
        };
    }
}
