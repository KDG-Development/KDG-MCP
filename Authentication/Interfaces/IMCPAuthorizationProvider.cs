using System.Reflection;
using System.Security.Claims;

namespace KDG.MCP.Authentication.Interfaces;

/// <summary>
/// Interface for checking authorization of MCP tool execution
/// </summary>
public interface IMCPAuthorizationProvider
{
    /// <summary>
    /// Determines if a user is authorized to execute a specific MCP tool method
    /// </summary>
    /// <param name="method">The MCP tool method to check authorization for</param>
    /// <param name="user">The authenticated user's claims principal</param>
    /// <returns>True if authorized, false if not authorized</returns>
    Task<bool> IsAuthorizedAsync(MethodInfo method, ClaimsPrincipal user);
}