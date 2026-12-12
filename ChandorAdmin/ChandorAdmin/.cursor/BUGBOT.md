
# Bugbot Code Review Rules

## 1. General Requirements
- Identify bugs, logical errors, security vulnerabilities, and performance issues.
- Check null handling, boundary conditions, and unexpected API responses.
- Identify duplicated or unnecessary code.
- Verify that new code follows the existing project architecture and conventions.
- Ensure changes do not introduce regressions in existing functionality.
- Report only actionable findings.
- Do not report purely stylistic preferences as bugs.

## 2. Blazor WebAssembly Architecture
- Follow the existing separation of concerns between components, services, DTOs, and models.
- Keep business logic out of Razor components whenever possible.
- Avoid duplicating business logic across multiple components.
- Use dependency injection for application services.
- Verify that services are registered correctly in Program.cs.
- Prefer reusable components over duplicated UI implementations.
- Ensure component parameters are correctly defined and validated.
- Avoid unnecessary component re-rendering.
- Dispose of subscriptions, timers, and event handlers when components are disposed.
- Use IDisposable or IAsyncDisposable when required.
- Verify correct handling of asynchronous component lifecycle methods.
- Avoid blocking the UI thread with synchronous operations.

## 3. API Communication and HTTP Services
- All backend data access must go through the existing API services and HTTP clients.
- Do not introduce direct database access or Entity Framework dependencies into the Blazor WebAssembly project.
- Avoid placing HttpClient calls directly inside Razor components when an application service already exists.
- Use asynchronous HTTP methods with async/await.
- Verify that HTTP responses are handled correctly.
- Check for appropriate handling of 400, 401, 403, 404, 409, 422, and 500 responses.
- Ensure unsuccessful HTTP responses do not silently produce incorrect application states.
- Handle network failures, timeouts, and unavailable API endpoints.
- Avoid unnecessary or duplicated API requests.
- Check that cancellation tokens are propagated where appropriate.
- Ensure request and response DTOs match the API contracts.
- Verify correct serialization and deserialization of API payloads.
- Avoid exposing internal API exceptions or sensitive server information to users.
- Ensure API base URLs are configured through application configuration rather than hardcoded throughout the codebase.

## 4. Authentication and Authorization
- Verify that authenticated API requests include the appropriate access token.
- Ensure authentication state is correctly maintained across application navigation.
- Check that expired or invalid tokens are handled appropriately.
- Verify that unauthorized API responses trigger the application's existing authentication handling mechanism.
- Do not expose access tokens, refresh tokens, passwords, or other credentials in logs or browser storage unnecessarily.
- Never hardcode credentials, secrets, or API keys.
- Verify that protected pages and components enforce the appropriate authorization requirements.
- Do not rely exclusively on client-side authorization to protect sensitive operations.
- Ensure the backend independently validates user permissions.
- Check that role-based and entity-based permissions are respected throughout the UI.

## 5. Security
- Identify cross-site scripting (XSS) vulnerabilities.
- Check unsafe use of MarkupString and dynamically rendered HTML.
- Identify insecure handling of user-supplied input.
- Verify that sensitive information is not exposed in browser logs, URLs, or client-side configuration.
- Check for insecure storage of authentication credentials.
- Ensure HTTPS is used for API communication in production.
- Identify potential open redirect vulnerabilities.
- Verify that file uploads and downloads are handled safely.
- Never assume that hidden UI elements or disabled buttons provide security.

## 6. State Management and Data Handling
- Verify that application state remains consistent across components.
- Check that loading, success, empty, and error states are handled appropriately.
- Avoid unnecessary API requests when data is already available.
- Ensure component state is updated correctly after successful API operations.
- Prevent stale data from overwriting more recent application state.
- Check for race conditions in asynchronous operations.
- Ensure forms are reset or updated correctly after successful submissions.
- Avoid unnecessary duplication of data between components.
- Verify correct handling of nullable DTO properties and optional API fields.
- Ensure collections and objects are initialized safely before rendering.

## 7. Forms and Validation
- Use the existing EditForm and validation architecture.
- Verify that forms have appropriate client-side validation.
- Ensure server-side validation errors are properly displayed.
- Check that required fields and data constraints are enforced.
- Prevent duplicate form submissions.
- Disable submission controls while requests are processing where appropriate.
- Ensure form data is correctly mapped to API request DTOs.
- Preserve user input when API validation fails.
- Verify that successful submissions update the UI appropriately.
- Check that cancellation and reset operations behave correctly.

## 8. Performance and Optimization
- Avoid unnecessary component re-rendering.
- Identify excessive API requests and redundant data fetching.
- Avoid loading large datasets when pagination or filtering is available.
- Prefer server-side pagination, filtering, and sorting for large datasets.
- Check for unnecessary object allocations and repeated data transformations.
- Avoid synchronous blocking operations.
- Identify memory leaks caused by undisposed resources or event subscriptions.
- Ensure long-running operations provide appropriate loading indicators.
- Avoid unnecessarily downloading large files or assets.
- Consider Blazor WebAssembly download size when introducing new dependencies.

## 9. Error Handling and Logging
- Use the application's existing exception handling and notification mechanisms.
- Ensure API errors are translated into meaningful user-facing messages.
- Avoid exposing stack traces or internal implementation details.
- Log useful diagnostic information without including sensitive data.
- Handle unexpected exceptions gracefully.
- Ensure loading indicators are reset in finally blocks where appropriate.
- Avoid swallowing exceptions without appropriate handling.
- Verify that failed operations do not leave the application in an inconsistent state.

## 10. Navigation and Routing
- Verify that route templates are correctly defined.
- Check that navigation parameters are validated.
- Ensure protected routes enforce the appropriate authorization requirements.
- Handle invalid or missing route parameters gracefully.
- Prevent unauthorized access through direct URL navigation.
- Verify that navigation after create, update, and delete operations behaves correctly.
- Avoid unnecessary full-page reloads.

## 11. Dependency Management
- Avoid introducing unnecessary NuGet dependencies.
- Check compatibility with the application's target .NET version.
- Identify outdated or vulnerable dependencies.
- Avoid adding dependencies that duplicate existing functionality.
- Verify that new dependencies are appropriate for Blazor WebAssembly and browser execution.

## 12. Code Review Standards
- Report only genuine, actionable findings.
- Prioritize findings using the following severity levels:
  - Critical: Severe security vulnerabilities or major data integrity issues.
  - High: Significant bugs, broken functionality, or authorization bypasses.
  - Medium: Incorrect behavior, performance problems, or missing error handling.
  - Low: Minor issues with limited functional impact.
- Reference the exact file and affected lines.
- Explain why each finding is a problem.
- Describe a concrete solution.
- Consider the surrounding code before reporting a finding.
- Do not flag code simply because another implementation is possible.
- Do not request changes for code that is already correct.
- Avoid reporting speculative issues without evidence.
- Do not automatically rewrite code or introduce architectural changes during a review.
- Focus reviews on the changes introduced by the pull request, while considering relevant existing code.
