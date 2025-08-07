using System.Reflection;
using System.Security.Claims;
using KDG.MCP.Authentication.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KDG.MCP.Authentication.Middleware;

/// <summary>
/// Middleware that handles authentication and authorization for MCP endpoints
/// </summary>
public class MCPAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<MCPAuthenticationMiddleware> _logger;

    public MCPAuthenticationMiddleware(
        RequestDelegate next,
        ILogger<MCPAuthenticationMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only process MCP-related requests
        if (!IsMCPRequest(context))
        {
            await _next(context);
            return;
        }

        _logger.LogDebug("Processing MCP authentication for request: {Path}", context.Request.Path);

        try
        {
            // Resolve scoped services from the request scope
            var tokenValidator = context.RequestServices.GetService<IMCPTokenValidator>();
            var authorizationProvider = context.RequestServices.GetService<IMCPAuthorizationProvider>();

            if (tokenValidator == null || authorizationProvider == null)
            {
                _logger.LogWarning("MCP authentication services not configured");
                await _next(context);
                return;
            }

            // Extract token from Authorization header
            var token = ExtractTokenFromRequest(context);
            
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogDebug("No token found in request");
                await HandleUnauthorized(context, "Authorization header missing or invalid");
                return;
            }

            // Validate token
            var user = await tokenValidator.ValidateTokenAsync(token);
            
            if (user == null)
            {
                _logger.LogDebug("Token validation failed");
                await HandleUnauthorized(context, "Invalid token");
                return;
            }

            // Set user in context for downstream processing
            context.User = user;

            // Check method-specific authorization if this is a tool execution request
            if (IsToolExecutionRequest(context))
            {
                var method = GetTargetMethod(context);
                if (method != null)
                {
                    var isAuthorized = await authorizationProvider.IsAuthorizedAsync(method, user);
                    
                    if (!isAuthorized)
                    {
                        _logger.LogDebug("Authorization failed for method: {MethodName}", method.Name);
                        await HandleForbidden(context, "Insufficient permissions");
                        return;
                    }
                }
            }

            _logger.LogDebug("MCP authentication successful for user: {UserId}", 
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            // Continue to next middleware
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during MCP authentication");
            await HandleInternalError(context, "Authentication error");
        }
    }

    private static bool IsMCPRequest(HttpContext context)
    {
        // Check if this is an MCP-related request that needs authentication
        var path = context.Request.Path.Value?.ToLowerInvariant();
        
        if (path == null) return false;
        
        // Exclude OpenAPI endpoints - they should be publicly accessible for discovery
        if (path.Contains("/openapi"))
        {
            return false;
        }
        
        // Include tool execution and other protected MCP endpoints
        return path.Contains("/mcp/tools/") ||
               path.Contains("/mcp/execute") ||
               path.EndsWith("/mcp") ||
               context.Request.Headers.ContainsKey("X-MCP-Request");
    }

    private static string? ExtractTokenFromRequest(HttpContext context)
    {
        // Extract token from Authorization header (Bearer token)
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        
        if (string.IsNullOrEmpty(authHeader))
            return null;

        // Check for Bearer token format
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authHeader.Substring("Bearer ".Length).Trim();
        }

        return null;
    }

    private static bool IsToolExecutionRequest(HttpContext context)
    {
        // Check if this is a tool execution request that needs method-level authorization
        // This could be based on endpoint pattern, request method, or other criteria
        var path = context.Request.Path.Value?.ToLowerInvariant();
        
        return path != null && (
            path.Contains("/tools/") ||
            path.Contains("/execute") ||
            context.Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase)
        );
    }

    private static MethodInfo? GetTargetMethod(HttpContext context)
    {
        // Extract the target method from the request
        // This implementation is a placeholder - the actual implementation would depend on
        // how MCP tool methods are mapped to HTTP requests
        
        // For now, return null to skip method-level authorization
        // Consumer applications can override this logic in their middleware configuration
        
        // TODO: Implement method resolution based on MCP tool routing
        return null;
    }

    private static async Task HandleUnauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";
        
        var response = new
        {
            error = "Unauthorized",
            message = message,
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
    }

    private static async Task HandleForbidden(HttpContext context, string message)
    {
        context.Response.StatusCode = 403;
        context.Response.ContentType = "application/json";
        
        var response = new
        {
            error = "Forbidden",
            message = message,
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
    }

    private static async Task HandleInternalError(HttpContext context, string message)
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        
        var response = new
        {
            error = "Internal Server Error",
            message = message,
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
    }
}