using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace DeviceManagementWebAPI.Middleware;

// Converts unhandled server exceptions into consistent RFC 7807 Problem Details responses.
public sealed class ExceptionHandlingMiddleware
{
    // Stores the next middleware component in the ASP.NET Core request pipeline.
    // Calling next(context) continues processing the current HTTP request.
    private readonly RequestDelegate next;

    // Stores the application logger injected by the ASP.NET Core dependency injection container.
    // The middleware uses it to record unexpected failures for developers and operators.
    private readonly ILogger<ExceptionHandlingMiddleware> logger;

    // Stores the current hosting environment, such as Development or Production.
    // This determines whether a safe generic message or a detailed exception message is returned.
    private readonly IHostEnvironment environment;

    // The traditional constructor initializes the fields that this middleware needs.
    // ASP.NET Core resolves RequestDelegate, logger, and environment through dependency injection
    // and passes their values when it constructs the middleware object.
    // Constructor calling in one line: app.UseMiddleware<ExceptionHandlingMiddleware>();
    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        // The "this" keyword distinguishes the private field on the left from the constructor parameter on the right.
        // Each field keeps the supplied dependency for later use while the pipeline processes requests.
        this.next = next;
        this.logger = logger;
        this.environment = environment;
    }

    // InvokeAsync is called by ASP.NET Core for every HTTP request that reaches this middleware.
    // It forwards the request to the rest of the pipeline and catches an exception that reaches this boundary.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // The await keyword waits for the next middleware and controller work to finish.
            // If all downstream code succeeds, this middleware simply returns and leaves the normal response unchanged.
            await next(context);
        }
        catch (Exception exception)
        {
            // This catch block is the global final safety net for unhandled server exceptions.
            // LogError records the exception itself, HTTP method, and path so operators can diagnose the failure.
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);

            // A server that could not complete the request is represented by HTTP 500 Internal Server Error.
            // application/problem+json tells the client that the body follows the structured Problem Details format.
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/problem+json";

            // ProblemDetails creates the RFC 7807 response object.
            // Status is the numeric HTTP result, title is a short summary, and instance identifies the request path.
            ProblemDetails problem = new ProblemDetails
            {
                Status = (int)HttpStatusCode.InternalServerError,
                Title = "An unexpected server error occurred.",
                Type = "https://tools.ietf.org/html/rfc7807#section-3.1",
                Instance = context.Request.Path,

                // Development mode exposes exception.Message to help developers debug the local application.
                // Production mode deliberately hides implementation details and returns a safe message that does not reveal secrets or internal paths.
                Detail = environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please try again later."
            };

            // CamelCase makes the JSON property names use names such as "status", "title", and "detail"
            // instead of the PascalCase property names used by the C# ProblemDetails class.
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            // Serialize the ProblemDetails object to JSON and write it into the HTTP response body.
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, options));
        }
    }
}
