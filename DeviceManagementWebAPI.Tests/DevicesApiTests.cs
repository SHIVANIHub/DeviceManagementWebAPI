using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DeviceManagementWebAPI.Tests;

// Verifies the public HTTP contract through the ASP.NET Core test server.
public sealed class DevicesApiTests
{
    // Confirms that a valid device can be created and then retrieved.
    [Fact]
    public async Task CreateDevice_ReturnsCreatedAndDeviceCanBeRetrieved()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        // Generate a valid, unused name such as Switch-910 through Switch-999.
        // Random.Shared.Next includes 910 but excludes 1000, so 999 is possible.
        // The three-digit suffix satisfies the API's Word-123 device-name rule.
        var deviceName = $"Switch-{Random.Shared.Next(910, 1000):D3}";

        var createResponse = await client.PostAsync(
            "/api/devices",
            JsonContent($$"""
            {
              "deviceName": "{{deviceName}}",
              "deviceType": "Switch",
              "sku": "Cisco",
              "firmwareVersion": "17.9.4"
            }
            """));
        /*
         * These were part of the Device domain model (before DTO), but they are not part of the CreateDeviceRequest contract DTO. The API ignores these properties when creating a device.
         * "state": "Online",
         * "maintenanceMode": false,
         * "configuration": null
         */

        var getResponse = await client.GetAsync($"/api/devices/{deviceName}");

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    // Confirms that invalid request data is rejected automatically before the action executes.
    [Fact]
    public async Task CreateDevice_WithInvalidRequest_ReturnsBadRequest()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.PostAsync(
            "/api/devices",
            JsonContent("""
            {
              "deviceName": "InvalidDeviceName",
              "deviceType": "Switch",
              "sku": "",
              "firmwareVersion": "",
              "state": "Online"
            }
            """));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Confirms that duplicate creation returns conflict and missing resources return not found.
    [Fact]
    public async Task DeviceEndpoints_ReturnExpectedConflictAndNotFoundResponses()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        // Use a three-digit suffix in the valid device-name range. The upper bound
        // is exclusive, which is why 1000 produces values through 999.
        var deviceName = $"Switch-{Random.Shared.Next(910, 1000):D3}";
        var requestJson = $$"""
        {
          "deviceName": "{{deviceName}}",
          "deviceType": "Switch",
          "sku": "Cisco",    
          "firmwareVersion": "17.9.4"
        }
        """;
        /* This property is not part of the CreateDeviceRequest contract DTO, but it was part of the Device domain model (before DTO). The API ignores this property when creating a device, so it is safe to include it in the request body for testing purposes.
                "state": "Online"
          */

        var firstResponse = await client.PostAsync("/api/devices", JsonContent(requestJson));
        var duplicateResponse = await client.PostAsync("/api/devices", JsonContent(requestJson));
        var missingResponse = await client.GetAsync("/api/devices/Switch-999");

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    // Confirms that the lifecycle endpoints enforce maintenance mode and decommissioning rules.
    [Fact]
    public async Task DeviceLifecycle_ReturnsExpectedStatusCodes()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var maintenanceResponse = await client.PostAsync(
            "/api/devices/Switch-101/maintenance", content: null);
        var firmwareResponse = await client.PutAsync(
            "/api/devices/Switch-101/firmware", JsonContent("{\"firmwareVersion\":\"17.9.5\"}"));
        var exitResponse = await client.DeleteAsync("/api/devices/Switch-101/maintenance");
        var decommissionResponse = await client.DeleteAsync("/api/devices/Switch-101");
        var secondDecommissionResponse = await client.DeleteAsync("/api/devices/Switch-101");

        Assert.Equal(HttpStatusCode.NoContent, maintenanceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, firmwareResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, exitResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, decommissionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, secondDecommissionResponse.StatusCode);
    }

    // Confirms that validation failures use a consistent RFC 7807 response contract.
    [Fact]
    public async Task CreateDevice_WithInvalidRequest_ReturnsValidationProblemDetails()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.PostAsync(
            "/api/devices",
            JsonContent("""
            {
              "deviceName": "InvalidDeviceName",
              "deviceType": "Switch",
              "sku": "",
              "firmwareVersion": ""
            }
            """));

        // Verify both HTTP semantics and the RFC 7807 media type before inspecting the JSON payload.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType?.ToString());

        // Parse the response body and read only the documented fields needed for this contract assertion.
        var json = await response.Content.ReadAsStringAsync();
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var root = document.RootElement;

        // These assertions protect the status and title values and require a structured errors collection.
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("The request contains invalid values.", root.GetProperty("title").GetString());
        Assert.True(root.TryGetProperty("errors", out var errors));
        Assert.True(errors.ValueKind == System.Text.Json.JsonValueKind.Object);
    }

    // Confirms that missing and duplicate resources use distinct Problem Details contracts.
    [Fact]
    public async Task MissingAndDuplicateDevices_ReturnProblemDetails()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        // The missing-device request exercises the controller's not-found Problem Details branch.
        var missingResponse = await client.GetAsync("/api/devices/Switch-999");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
        Assert.Contains("application/problem+json", missingResponse.Content.Headers.ContentType?.ToString());

        var missingJson = await missingResponse.Content.ReadAsStringAsync();
        using var missingDocument = System.Text.Json.JsonDocument.Parse(missingJson);
        Assert.Equal("Device not found.", missingDocument.RootElement.GetProperty("title").GetString());

        var requestJson = """
        {
          "deviceName": "Switch-910",
          "deviceType": "Switch",
          "sku": "Cisco",
          "firmwareVersion": "17.9.4"
        }
        """;

        // Send the same payload twice: the first request creates the resource and the second detects the duplicate.
        var firstResponse = await client.PostAsync("/api/devices", JsonContent(requestJson));
        var duplicateResponse = await client.PostAsync("/api/devices", JsonContent(requestJson));

        // The successful status differs from the conflict status, while both business outcomes remain machine-readable.
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Contains("application/problem+json", duplicateResponse.Content.Headers.ContentType?.ToString());

        var duplicateJson = await duplicateResponse.Content.ReadAsStringAsync();
        using var duplicateDocument = System.Text.Json.JsonDocument.Parse(duplicateJson);
        Assert.Equal("Device already exists.", duplicateDocument.RootElement.GetProperty("title").GetString());
    }

    // Creates a test server using the application's real startup configuration.
    private static WebApplicationFactory<Program> CreateFactory() => new();
    /*
     *  private static WebApplicationFactory<Program> CreateFactory()
        {
            WebApplicationFactory<Program> factory =
                new WebApplicationFactory<Program>();

            return factory;
        }
    */

    // Creates an HTTPS client so the application's HTTPS redirection middleware is satisfied.
    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        WebApplicationFactoryClientOptions options =
            new WebApplicationFactoryClientOptions();

        options.BaseAddress = new Uri("https://localhost");

        HttpClient client = factory.CreateClient(options);

        return client;
    }
    /*
     * // Simplied way of writing above code:
        private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
            factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
    */

    // Creates JSON content with the media type expected by the controller model binder.
    private static StringContent JsonContent(string json)
    {
        var content = new StringContent(json);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }
}
