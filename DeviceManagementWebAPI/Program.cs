
using DeviceManagementWebAPI.Filters;
using DeviceManagementWebAPI.Middleware;
using DeviceManagementWebAPI.Validators;
// Provides the FluentValidation interfaces used when registering validators.
using FluentValidation;
// Provides ASP.NET Core integration for automatic request model validation.
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using DeviceManagementWebAPI.Services;
using DeviceManagementWebAPI.Storage;
using System.Text.Json.Serialization;

namespace DeviceManagementWebAPI;

// Provides the application entry point and dependency injection configuration.
public class Program
{
    // Builds the web host, registers application services, and starts the API.
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Registers MVC controllers for attribute-routed API endpoints.
        //// builder.Services.AddControllers();
        // The converter writes enum names such as "Switch" and "Online" instead of numbers.
        builder.Services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        // Returns validation failures as RFC 7807 Problem Details instead of framework defaults.
        // This factory handles automatic [ApiController] model-state failures as well as FluentValidation failures.
        // ValidationProblemDetails adds an "errors" object while retaining the standard problem fields.
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                ValidationProblemDetails problem = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "The request contains invalid values.",
                    Type = "https://tools.ietf.org/html/rfc7807#validation",
                    Instance = context.HttpContext.Request.Path
                };

                return new BadRequestObjectResult(problem)
                {
                    ContentTypes = { "application/problem+json" }
                };
            };
        });

        // Enables FluentValidation to execute validators during ASP.NET Core model binding
        // and add failures to ModelState before controller actions run.
        builder.Services.AddFluentValidationAutoValidation();
        // Discovers and registers validators from the application's validator assembly.
        // Scans the assembly containing CreateDeviceRequestValidator (DTO level) and registers every FluentValidation
        // validator it finds so validators can be resolved through dependency injection.
        builder.Services.AddValidatorsFromAssemblyContaining<CreateDeviceRequestValidator>();

        // Registers the development OpenAPI document endpoint.
        builder.Services.AddOpenApi();

        ////Dependency Injection (DI): is a design pattern that allows a class to receive its dependencies from an external source rather than creating them itself.
        // Registers the device service that contains lifecycle business rules.
        builder.Services.AddSingleton<IDeviceService, DeviceService>();
        // Registers the singleton inventory(Singleton only for In-memory storage initially, later will use Scoped DbContext) so data survives across requests.
        builder.Services.AddSingleton<IDeviceStore, InMemoryDeviceStore>();
        
        // Registers the action filter used to audit controller calls.
        builder.Services.AddScoped<AuditActionFilter>();
        // Registers the filter that validates device names before controller actions run.
        builder.Services.AddScoped<DeviceNameValidationActionFilter>();

        var app = builder.Build();

        // Maps the OpenAPI document only in the development environment.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        // Converts unexpected exceptions into a consistent Problem Details response.
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        // Adds request timing and structured request logging to the pipeline.
        app.UseMiddleware<RequestLoggingMiddleware>();
        // Redirects HTTP requests to HTTPS using the launch profile settings.
        app.UseHttpsRedirection();
        // Enables authorization middleware for future secured endpoints.
        app.UseAuthorization();
        // Maps controller routes into the request pipeline.
        app.MapControllers();

        // Kestral server starts listening for HTTP requests.
        app.Run();
    }
}
