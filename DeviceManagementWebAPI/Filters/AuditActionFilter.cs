using Microsoft.AspNetCore.Mvc.Filters;

namespace DeviceManagementWebAPI.Filters;

// Logs controller action execution to provide a simple audit trail for API calls.
public sealed class AuditActionFilter(ILogger<AuditActionFilter> logger) : IActionFilter
{
    // Logs the action before controller execution begins.
    public void OnActionExecuting(ActionExecutingContext context)
    {
        logger.LogInformation("Executing action {ActionName} for {HttpMethod} {Path}", context.ActionDescriptor.DisplayName, context.HttpContext.Request.Method, context.HttpContext.Request.Path);
    }

    // Logs the action after controller execution completes.
    public void OnActionExecuted(ActionExecutedContext context)
    {
        logger.LogInformation("Completed action {ActionName}", context.ActionDescriptor.DisplayName);
    }
}
