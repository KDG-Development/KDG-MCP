using System.Security.Claims;
using KDG.MCP.Authentication.Interfaces;
using Microsoft.Extensions.Logging;

namespace KDG.MCP.Authentication.Providers;

/// <summary>
/// Base token validator with common functionality.
/// Consumer applications should inherit from this and implement ValidateTokenCore.
/// </summary>
public abstract class BaseTokenValidator : IMCPTokenValidator
{
    protected readonly ILogger _logger;

    protected BaseTokenValidator(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            _logger.LogDebug("Token validation failed: empty or null token");
            return null;
        }

        try
        {
            var principal = await ValidateTokenCore(token);
            
            if (principal?.Identity?.IsAuthenticated == true)
            {
                _logger.LogDebug("Token validation successful for user: {UserId}", 
                    principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            }
            else
            {
                _logger.LogDebug("Token validation failed: invalid token or user");
            }

            return principal;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Token validation failed with exception");
            return null;
        }
    }

    /// <summary>
    /// Override this method in consumer applications to implement specific token validation logic
    /// </summary>
    /// <param name="token">The token to validate</param>
    /// <returns>ClaimsPrincipal if valid, null if invalid</returns>
    protected abstract Task<ClaimsPrincipal?> ValidateTokenCore(string token);
}