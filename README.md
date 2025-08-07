# KDG.MCP - Model Context Protocol Framework

Expose ASP.NET Core application functionality to AI agents by adding attributes to existing request objects. No code duplication, no manual parameter extraction.

Uses the modern Streamable HTTP transport for reliable, infrastructure-friendly communication.

## Installation

```xml
<ProjectReference Include="path\to\KDG.MCP\KDG.MCP.csproj" />
```

## Usage

### 1. Register MCP in Program.cs

**Basic setup (no authentication):**
```csharp
builder.Services.AddKDGMCP("Expose core functionality for AI agent integration");

app.MapMcp();
```

**With authentication for Microsoft Copilot Studio:**
```csharp
builder.Services.AddKDGMCP(auth => auth
    .WithTokenValidator<YourTokenValidator>()
    .WithAuthorizationProvider<YourAuthorizationProvider>(),
    "Expose core functionality for AI agent integration");

app.UseAuthentication();
app.UseAuthorization();
app.UseMCPAuthentication(); // Add MCP auth middleware
app.MapMcp();
```

### 2. Add attributes to existing request objects
```csharp
public class ProductSearchRequest
{
    [McpProperty("page", "Page number", DefaultValue = 1)]
    public int Page { get; set; } = 1;
    
    [McpProperty("search", "Search term filter")]
    public string? SearchTerm { get; set; }
}
```

### 3. Implement authentication providers (if using auth)
```csharp
public class YourTokenValidator : IMCPTokenValidator
{
    private readonly IAuthService _authService;
    
    public YourTokenValidator(IAuthService authService)
    {
        _authService = authService;
    }
    
    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
    {
        var user = _authService.ValidateToken(token);
        if (user == null) return null;
        
        // Convert to ClaimsPrincipal with roles and permissions
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role.Name)
        };
        
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
    }
}

public class YourAuthorizationProvider : IMCPAuthorizationProvider
{
    public async Task<bool> IsAuthorizedAsync(MethodInfo method, ClaimsPrincipal user)
    {
        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        if (authAttr == null) return true;
        
        if (!user.Identity.IsAuthenticated) return false;
        
        // Check roles if specified
        if (!string.IsNullOrEmpty(authAttr.Roles))
        {
            var requiredRoles = authAttr.Roles.Split(',');
            return requiredRoles.Any(role => user.IsInRole(role.Trim()));
        }
        
        return true;
    }
}
```

### 4. Create MCP tools
```csharp
[McpServerToolType]
public static class ProductTools
{
    [McpServerTool]
    [Description("Search products")]
    [Authorize(Roles = "Admin,Manager")] // Secure with auth
    public static async Task<object> GetProducts(
        ProductSearchRequest request, // Auto-mapped!
        IProductRepository repository)
    {
        return await repository.GetProductsAsync(request);
    }
}
```

## Endpoints

- **MCP Server**: `/message` (Streamable HTTP transport for AI agents)
- **OpenAPI Spec**: `/api/mcp/openapi.json`
- **Swagger UI**: `/api/mcp/swagger`

## Microsoft Copilot Studio Integration

Securely expose your MCP tools to Microsoft Copilot Studio using OAuth 2.0 authentication.

**Quick Setup:**
1. Configure Azure AD app registration
2. Create custom connector in Copilot Studio  
3. Use MCP tools in copilot topics

**📖 [Complete Integration Guide](docs/copilot-studio-integration.md)**

Includes step-by-step Azure AD setup, Copilot Studio configuration, security best practices, and troubleshooting tips.

## Troubleshooting

**Tools not appearing in OpenAPI spec:**
- Ensure class has `[McpServerToolType]` and methods have `[McpServerTool]`
- Verify request object properties have `[McpProperty]` attributes

**Auto-mapping errors:**
- Check parameter names match between MCP calls and `[McpProperty]` names
- Ensure request object has parameterless constructor

**Authentication errors:**
- Verify `UseMCPAuthentication()` is called after `UseAuthentication()` and `UseAuthorization()`
- Check that token validator and authorization provider are properly registered
- Ensure OpenAPI endpoints (`/api/mcp/openapi.json`) are publicly accessible
- Verify Bearer token format: `Authorization: Bearer <jwt-token>`

**Copilot Studio issues:**
- See the [Copilot Studio Integration Guide](docs/copilot-studio-integration.md#troubleshooting) for detailed troubleshooting

Test tools at `/api/mcp/swagger` and review spec at `/api/mcp/openapi.json`