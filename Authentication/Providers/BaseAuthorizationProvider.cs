using System.Reflection;
using System.Security.Claims;
using KDG.MCP.Authentication.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;

namespace KDG.MCP.Authentication.Providers;

/// <summary>
/// Base authorization provider that reads [Authorize] attributes and supports custom permission checking.
/// Consumer applications should inherit from this and implement HasCustomPermissionAsync for their permission system.
/// </summary>
public abstract class BaseAuthorizationProvider : IMCPAuthorizationProvider
{
    protected readonly ILogger _logger;

    protected BaseAuthorizationProvider(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> IsAuthorizedAsync(MethodInfo method, ClaimsPrincipal user)
    {
        if (method == null)
            throw new ArgumentNullException(nameof(method));

        // Check for [Authorize] attribute
        var authorizeAttribute = method.GetCustomAttribute<AuthorizeAttribute>();
        
        // If no [Authorize] attribute, allow access (same as controllers)
        if (authorizeAttribute == null)
        {
            _logger.LogDebug("Method {MethodName} has no [Authorize] attribute, allowing access", method.Name);
            return true;
        }

        // [Authorize] attribute present - user must be authenticated
        if (user?.Identity?.IsAuthenticated != true)
        {
            _logger.LogDebug("Method {MethodName} requires authentication but user is not authenticated", method.Name);
            return false;
        }

        // Check role requirements from [Authorize(Roles="...")]
        if (!string.IsNullOrEmpty(authorizeAttribute.Roles))
        {
            var requiredRoles = authorizeAttribute.Roles.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                                          .Select(r => r.Trim())
                                                          .ToArray();

            var hasRequiredRole = requiredRoles.Any(role => user.IsInRole(role));
            
            if (!hasRequiredRole)
            {
                _logger.LogDebug("Method {MethodName} requires roles [{Roles}] but user does not have any of these roles", 
                    method.Name, string.Join(", ", requiredRoles));
                return false;
            }
        }

        // Check custom permission attributes (implemented by consumer)
        var hasCustomPermissions = await HasCustomPermissionAsync(method, user);
        if (!hasCustomPermissions)
        {
            _logger.LogDebug("Method {MethodName} custom permission check failed for user {UserId}", 
                method.Name, user.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            return false;
        }

        _logger.LogDebug("Method {MethodName} authorization successful for user {UserId}", 
            method.Name, user.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        
        return true;
    }

    /// <summary>
    /// Override this method in consumer applications to implement custom permission checking logic
    /// </summary>
    /// <param name="method">The method to check permissions for</param>
    /// <param name="user">The authenticated user</param>
    /// <returns>True if user has required permissions, false otherwise</returns>
    protected abstract Task<bool> HasCustomPermissionAsync(MethodInfo method, ClaimsPrincipal user);
}