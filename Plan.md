# DeviceManagementWebAPI Roadmap

## Purpose

This document records the concepts already implemented in the API and the remaining work in an order that builds a practical learning curve. Each phase should be completed with tests and documentation before moving to the next phase.

## Current implementation

### Platform and application foundation

- [x] .NET 9 ASP.NET Core Web API project.
- [x] Nullable reference types and implicit usings enabled.
- [x] Conventional application startup through `Program.cs`.
- [x] Development HTTP and HTTPS launch profiles.
- [x] OpenAPI endpoint available in the development environment.

### HTTP API fundamentals

- [x] Attribute-routed controllers.
- [x] REST-style endpoints for listing, retrieving, creating, updating, and deleting devices.
- [x] HTTP status codes for successful operations and expected business failures.
- [x] JSON request and response model binding.
- [x] String-based JSON enum serialization for values such as `Switch` and `Online`.
- [x] `[ApiController]` behavior for automatic invalid model-state responses.

### Domain and service design

- [x] Device domain model and device-related enums.
- [x] Separate service interface and service implementation.
- [x] Business rules for maintenance mode, firmware upgrades, configuration updates, duplicate devices, and decommissioning.
- [x] Thread-safe in-memory device store.
- [x] Clone-based storage protection so callers cannot mutate stored records directly.
- [x] `TryAdd`, `TryUpdate`, and `TryRemove` operations for expected operation failures.

### Dependency injection

- [x] Singleton registration for the in-memory store.
- [x] Singleton registration for the device service.
- [x] Scoped registration for controller filters.
- [x] Validator registration through assembly scanning.

### Middleware and filters

- [x] Request timing and structured request logging middleware.
- [x] Controller action audit filter.
- [x] Device-name validation action filter.

### FluentValidation

- [x] `FluentValidation.AspNetCore` integration.
- [x] Automatic validation during ASP.NET Core model binding.
- [x] Validator assembly scanning and dependency injection registration.
- [x] Device creation validation:
  - Required device name, SKU, and firmware version.
  - Device name length and `Word-123` format.
  - Valid device type enum value.
  - SKU and firmware version length limits.
- [x] Firmware upgrade request validation.
- [x] Device configuration request validation.
- [x] HTTP examples covering missing values, invalid formats, invalid enums, and blank values.

### Verification currently available

- [x] Solution builds successfully on .NET 9.
- [x] Manual endpoint scenarios are documented in `DeviceManagementWebAPI.http`.
- [x] Dedicated `DeviceManagementWebAPI.Tests` project targets .NET 9.
- [x] Unit tests cover validators, storage isolation, duplicate handling, and service lifecycle rules.
- [x] API integration tests cover creation, retrieval, validation failures, conflicts, missing devices, and lifecycle status codes.
- [x] `dotnet test` passes with 11 tests.

## Remaining roadmap

### Phase 1 — Automated tests and baseline quality

**Goal:** Protect the existing behavior before structural changes are introduced. **Completed.**

- [x] Add unit tests for the device service and in-memory store.
- [x] Add validator tests for valid and invalid requests.
- [x] Add API integration tests for status codes, response bodies, and lifecycle transitions.
- [x] Cover duplicate, missing-device, invalid-state, and maintenance-mode scenarios.
- [x] Add a repeatable test command to the solution documentation and CI.

**Concepts learned:** test boundaries, unit testing, integration testing, test fixtures, and regression protection.

### Phase 2 — DTO separation and API contracts

**Goal:** Stop exposing the domain model directly through the HTTP API.

DTOs are needed because the domain model represents internal application state, while an API
contract represents the smaller, stable set of data that clients are allowed to send and receive.
Keeping those shapes separate prevents clients from setting sensitive server-managed values such as operational
state or maintenance mode, avoids exposing sensitive internal fields when the domain changes, and lets the API
evolve without requiring clients to understand the business model. The DTO is like a package label:
it contains exactly what crosses the boundary, while the domain model remains protected inside the application.

- [x] Add request DTOs such as `CreateDeviceRequest`.
- [x] Add response DTOs such as `DeviceResponse`.
- [x] Keep internal state and server-managed properties out of client input.
- [x] Move or adapt validators to request DTOs.
- [x] Add explicit mapping between DTOs and domain models.
- [x] Update API examples and tests to use the DTO contracts.

**Concepts learned:** API contracts, encapsulation, mapping, and backward-compatible model design.

### Phase 3 — Consistent errors and API documentation

**Goal:** Make errors predictable for clients and safer for production.

Consistent error handling gives every client a stable boundary: successful responses describe resources, while failures describe the problem using the same structured fields. RFC 7807 `ProblemDetails` represents that contract with status, title, detail, type, and instance information. This phase separates expected validation or business failures from unexpected exceptions, so clients can react reliably without receiving internal stack details or database information in production.

**Try/catch exception handling vs. global exception handling:**

A `try/catch` block handles an exception inside a specific method or operation. It is useful when the code knows exactly how to recover, such as retrying a service call or throwing a clearer application error. The catch block usually belongs close to the failing operation.

Analogy: a factory worker notices a particular machine overheating and immediately shuts down that machine. This is a local, specialized response.

Global exception handling is a shared safety net placed around the complete ASP.NET Core request pipeline. A middleware catch block receives exceptions that were not handled by a specific controller, service, or filter and converts them into one consistent HTTP response. This is useful for unexpected failures that the application can report but not fully recover from.

Analogy: the factory also has a central emergency system that handles any alarm the local workers did not handle. It records what happened and sends one standard status report instead of letting the whole factory stop without explanation.

In this project, validation and known business outcomes are handled directly by the normal request flow and return `ProblemDetails`. `ExceptionHandlingMiddleware` is the final safety net for unhandled exceptions. Development can expose the real exception message for debugging, while production returns a safe generic message.

**What does RFC mean?:** RFC means "Request for Comments." It is a numbered technical document that describes internet standards and agreed formats. An RFC is a specification; it does not mean that every API must use it, but following it makes the API more predictable for other developers and tools.

**What is RFC 7807?:** RFC 7807 is the internet standard for describing an HTTP API problem in a machine-readable JSON or XML format. It gives APIs a common way to answer, "Something failed; what kind of failure was it?"

**What is `ProblemDetails`?:** `ProblemDetails` is ASP.NET Core's implementation of the RFC 7807 response shape. It usually contains:

- `type`: a reference that identifies the type of problem.
- `title`: a short, human-readable summary, for example "Device not found."
- `status`: the HTTP status number, such as 404 or 409.
- `detail`: a more specific explanation of what happened.
- `instance`: the request path or resource related to the problem.
- `errors`: extra validation errors when `ValidationProblemDetails` is used.

Analogy: instead of a customer service desk saying only "No," `ProblemDetails` gives a standard ticket with the problem category, summary, details, status code, and which request or device is involved.

The implementation uses one global exception middleware as the final safety net, ASP.NET Core validation configuration for FluentValidation failures, and controller response metadata for OpenAPI.

- [x] Add global exception-handling middleware.
- [x] Return consistent RFC 7807 `ProblemDetails` responses.
- [x] Standardize validation, not-found, conflict, invalid-state, and unexpected-error responses.
- [x] Ensure exception details are not exposed outside development.
- [x] Document response schemas and error examples in OpenAPI.

**Concepts learned:** exception boundaries, error contracts, HTTP semantics, secure diagnostics, and API documentation.

### Phase 4 — CORS, health checks, and operational basics

**Goal:** Prepare the API for a frontend and basic deployment monitoring.

- [ ] Add configuration-based CORS policies.
- [ ] Allow only approved origins, methods, and headers.
- [ ] Keep development and production CORS settings separate.
- [ ] Add liveness and readiness health endpoints.
- [ ] Add correlation IDs and improve structured request logging.
- [ ] Add request-size and timeout limits where appropriate.

**Concepts learned:** browser security, cross-origin policies, service health, and observability.

### Phase 5 — EF Core persistence

**Goal:** Replace process-local storage with durable data storage.

- [ ] Introduce an EF Core `DbContext`.
- [ ] Define persistence entities and database configuration.
- [ ] Configure keys, indexes, constraints, and relationships.
- [ ] Add migrations and a local development database.
- [ ] Replace or adapt the in-memory store behind the existing service boundary.
- [ ] Add persistence integration tests.
- [ ] Plan concurrency behavior for simultaneous device updates.

**Concepts learned:** ORM mapping, database schema design, migrations, persistence boundaries, and concurrency.

### Phase 6 — Asynchronous programming

**Goal:** Apply asynchronous programming where it provides value, primarily around database and external I/O.

- [ ] Learn `Task`, `Task<T>`, `async`, `await`, cancellation tokens, and exception propagation.
- [ ] Convert EF Core service and repository operations to asynchronous methods.
- [ ] Pass cancellation tokens from HTTP requests to persistence operations.
- [ ] Avoid fake async wrappers around in-memory CPU-bound operations.
- [ ] Update interfaces, controllers, tests, and documentation.
- [ ] Verify that cancellation and database failures produce consistent responses.

**Concepts learned:** non-blocking I/O, cancellation, async call chains, and scalability.

> Asynchronous programming is intentionally implemented after EF Core. The concepts can be studied earlier, but applying async to the in-memory store would add complexity without providing a meaningful I/O benefit.

### Phase 7 — Authentication and authorization

**Goal:** Secure the API before exposing it to untrusted clients.

- [ ] Choose an identity provider and JWT validation strategy.
- [ ] Configure authentication and token validation.
- [ ] Add authorization policies and roles.
- [ ] Protect read and mutation endpoints according to business permissions.
- [ ] Add authentication and authorization integration tests.
- [ ] Keep secrets and signing configuration outside source control.

**Concepts learned:** identity, claims, tokens, policies, roles, and least-privilege access.

> Authentication follows persistence here so the secured API has a stable contract and durable data model. It can be moved earlier if the API must be exposed before EF Core is implemented.

### Phase 8 — Rate limiting and security hardening

**Goal:** Reduce abuse risk and improve production safety.

- [ ] Add ASP.NET Core rate limiting policies.
- [ ] Apply stricter limits to mutation and authentication-related endpoints.
- [ ] Review HTTPS, security headers, request limits, and logging of sensitive data.
- [ ] Add secret management and environment-specific configuration.
- [ ] Perform dependency and vulnerability checks.

**Concepts learned:** abuse prevention, defense in depth, secure configuration, and operational security.

### Phase 9 — Caching and conditional requests

**Goal:** Improve read performance without serving stale device state incorrectly.

- [ ] Measure read patterns before introducing caching.
- [ ] Cache read-only device responses for a short, documented duration.
- [ ] Invalidate affected entries after create, update, maintenance, and delete operations.
- [ ] Add `ETag` or another conditional-request strategy for device lookups.
- [ ] Use distributed caching such as Redis only when multiple API instances require shared cache state.
- [ ] Add tests for cache hits, invalidation, expiration, and stale-data boundaries.

**Concepts learned:** cache-aside design, invalidation, HTTP caching, ETags, and distributed state.

> Caching is deliberately later because it should cache stable response DTOs and must account for the persistence and mutation model.

### Phase 10 — API scalability and product features

**Goal:** Improve usability and prepare the API for larger inventories and clients.

- [ ] Add pagination to device listings.
- [ ] Add filtering, sorting, and search with bounded query parameters.
- [ ] Add API versioning when contract changes require it.
- [ ] Consider idempotency for retryable create or command operations.
- [ ] Add background processing for long-running firmware workflows if needed.
- [ ] Add CI/CD, containerization, deployment configuration, and environment promotion.

**Concepts learned:** API evolution, distributed retries, background work, and deployment automation.

## Recommended delivery order

1. Automated tests and baseline quality.
2. DTO separation and stable API contracts.
3. Global exception handling and `ProblemDetails`.
4. CORS, health checks, and operational logging.
5. EF Core persistence and migrations.
6. Asynchronous service and persistence operations.
7. Authentication and authorization.
8. Rate limiting and security hardening.
9. Caching and conditional requests.
10. Pagination, filtering, versioning, and deployment improvements.

## Definition of done for each phase

A phase is complete when:

- The implementation is covered by appropriate tests.
- Existing endpoint behavior is preserved unless the contract change is intentional.
- Configuration is environment-aware.
- Documentation and HTTP examples are updated.
- The solution builds successfully.
- Security, error handling, and operational implications have been reviewed.
