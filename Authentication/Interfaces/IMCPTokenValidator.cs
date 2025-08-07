using System.Security.Claims;

namespace KDG.MCP.Authentication.Interfaces;

/// <summary>
/// Interface for validating authentication tokens in MCP requests
/// </summary>
public interface IMCPTokenValidator
{
    /// <summary>
    /// Validates a token and returns the associated claims principal
    /// </summary>
    /// <param name="token">The token to validate</param>
    /// <returns>ClaimsPrincipal if token is valid, null if invalid</returns>
    Task<ClaimsPrincipal?> ValidateTokenAsync(string token);
}