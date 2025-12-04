namespace UserManagementAPI;

public class AuthenticationMiddleware(ILogger<AuthenticationMiddleware> logger) : IMiddleware
{
    private const string ValidToken = "my-secret-token-12345"; // In production, use proper token validation

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // Skip authentication for root endpoint (health check)
        if (context.Request.Path == "/")
        {
            await next(context);
            return;
        }

        // Check for Authorization header
        if (!context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            logger.LogWarning("Missing Authorization header");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized. Missing authentication token." });
            return;
        }

        // Extract token (expecting format: "Bearer <token>")
        var token = authHeader.ToString();
        if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Invalid Authorization header format");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized. Invalid token format." });
            return;
        }

        var tokenValue = token.Substring("Bearer ".Length).Trim();

        // Validate token
        if (string.IsNullOrWhiteSpace(tokenValue) || tokenValue != ValidToken)
        {
            logger.LogWarning("Invalid token: {Token}", tokenValue);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized. Invalid authentication token." });
            return;
        }

        logger.LogInformation("Token validated successfully");
        await next(context);
    }
}