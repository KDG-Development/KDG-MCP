using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using System.Reflection;
using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using KDG.MCP.Core;
using KDG.MCP.AspNetCore;
using System.Text.Json;
using System.Linq;

namespace KDG.MCP.OpenAPI;

/// <summary>
/// Controller to expose OpenAPI specifications and tool execution for MCP tools
/// </summary>
[ApiController]
[Route("api/mcp")]
public class MCPOpenAPIController : ControllerBase
{
    private readonly string _serverName;
    private readonly string _version;
    private readonly string _description;
    private readonly IServiceProvider _serviceProvider;

    public MCPOpenAPIController(
        IOptions<McpServerOptions> mcpOptions, 
        IOptions<KDGMCPOptions> kdgOptions,
        IServiceProvider serviceProvider)
    {
        var serverInfo = mcpOptions.Value.ServerInfo;
        _serverName = serverInfo?.Name ?? "MCP Server";
        _version = serverInfo?.Version ?? "1.0.0";
        _description = kdgOptions.Value.Description;
        _serviceProvider = serviceProvider;
    }

    private DynamicOpenAPIGenerator GetGenerator()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        
        // Check if authentication is configured by looking for IMCPTokenValidator in DI container
        var hasAuthentication = _serviceProvider.GetService<KDG.MCP.Authentication.Interfaces.IMCPTokenValidator>() != null;
        
        return new DynamicOpenAPIGenerator(_serverName, _version, baseUrl, _description, hasAuthentication);
    }

    /// <summary>
    /// Get OpenAPI specification in JSON format
    /// </summary>
    [HttpGet("openapi.json")]
    [Produces("application/json")]
    public IActionResult GetOpenApiJson()
    {
        try
        {
            var generator = GetGenerator();
            var json = generator.GenerateOpenApiJson();
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to generate OpenAPI JSON", details = ex.Message });
        }
    }

    /// <summary>
    /// Get OpenAPI specification in YAML format
    /// </summary>
    [HttpGet("openapi.yaml")]
    [Produces("application/x-yaml")]
    public IActionResult GetOpenApiYaml()
    {
        try
        {
            var generator = GetGenerator();
            var yaml = generator.GenerateOpenApiYaml();
            return Content(yaml, "application/x-yaml");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to generate OpenAPI YAML", details = ex.Message });
        }
    }

    /// <summary>
    /// Execute an MCP tool via HTTP request
    /// </summary>
    [HttpPost("tools/{toolName}")]
    [Produces("application/json")]
    public async Task<IActionResult> ExecuteTool(string toolName, [FromBody] Dictionary<string, object?>? arguments)
    {
        try
        {
            var tool = FindMCPTool(toolName);
            if (tool == null)
            {
                return NotFound(new { error = $"Tool '{toolName}' not found" });
            }

            // Provide empty dictionary if no arguments provided
            var safeArguments = arguments ?? new Dictionary<string, object?>();
            var result = await ExecuteMCPTool(tool, safeArguments);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Tool execution failed", details = ex.Message });
        }
    }

    private MethodInfo? FindMCPTool(string toolName)
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

        foreach (var assembly in assemblies)
        {
            try
            {
                var types = assembly.GetTypes()
                    .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

                foreach (var type in types)
                {
                    var method = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m => 
                            m.GetCustomAttribute<McpServerToolAttribute>() != null &&
                            string.Equals(m.Name, toolName, StringComparison.OrdinalIgnoreCase));

                    if (method != null)
                        return method;
                }
            }
            catch (ReflectionTypeLoadException)
            {
                continue;
            }
        }

        return null;
    }

    private async Task<object> ExecuteMCPTool(MethodInfo method, Dictionary<string, object?> arguments)
    {
        var parameters = method.GetParameters();
        var args = new object[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            
            if (param.ParameterType == typeof(Dictionary<string, object?>))
            {
                // Legacy approach - pass raw arguments dictionary
                args[i] = arguments;
            }
            else if (McpRequestMapper.HasMcpProperties(param.ParameterType))
            {
                // New approach - auto-map to existing business object with MCP properties
                args[i] = McpRequestMapper.MapToRequestObject(param.ParameterType, arguments);
            }
            else if (IsSimpleParameterType(param.ParameterType))
            {
                // Map simple parameter types from arguments by parameter name
                args[i] = MapSimpleParameter(param, arguments) ?? GetDefaultValue(param.ParameterType) ?? throw new InvalidOperationException($"Cannot resolve parameter '{param.Name}' of type '{param.ParameterType.Name}'");
            }
            else
            {
                // Resolve service dependencies from DI container
                args[i] = _serviceProvider.GetRequiredService(param.ParameterType);
            }
        }

        var result = method.Invoke(null, args);
        
        if (result is Task task)
        {
            await task;
            var property = task.GetType().GetProperty("Result");
            return property?.GetValue(task) ?? new { success = true };
        }

        return result ?? new { success = true };
    }

    private static bool IsSimpleParameterType(Type type)
    {
        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        
        return underlyingType.IsPrimitive ||
               underlyingType == typeof(string) ||
               underlyingType == typeof(Guid) ||
               underlyingType == typeof(DateTime) ||
               underlyingType == typeof(DateTimeOffset) ||
               underlyingType == typeof(TimeSpan) ||
               underlyingType == typeof(decimal) ||
               underlyingType.IsEnum;
    }

    private static object? MapSimpleParameter(ParameterInfo param, Dictionary<string, object?> arguments)
    {
        var paramName = param.Name;
        if (paramName == null) return GetDefaultValue(param.ParameterType);

        // Try case-sensitive match first
        if (arguments.TryGetValue(paramName, out var value))
        {
            if (value == null)
            {
                if (Nullable.GetUnderlyingType(param.ParameterType) != null || !param.ParameterType.IsValueType)
                {
                    return null;
                }
                return GetDefaultValue(param.ParameterType);
            }

            // Convert the value to the target type
            return ConvertToTargetType(value, param.ParameterType);
        }

        // Try case-insensitive match as fallback
        var matchingKey = arguments.Keys.FirstOrDefault(k => 
            string.Equals(k, paramName, StringComparison.OrdinalIgnoreCase));
        
        if (matchingKey != null && arguments.TryGetValue(matchingKey, out value))
        {
            if (value == null)
            {
                if (Nullable.GetUnderlyingType(param.ParameterType) != null || !param.ParameterType.IsValueType)
                {
                    return null;
                }
                return GetDefaultValue(param.ParameterType);
            }

            // Convert the value to the target type
            return ConvertToTargetType(value, param.ParameterType);
        }

        // Parameter not found in arguments
        if (param.HasDefaultValue)
        {
            return param.DefaultValue;
        }

        // Check if it's nullable or reference type
        if (Nullable.GetUnderlyingType(param.ParameterType) != null || !param.ParameterType.IsValueType)
        {
            return null;
        }

        return GetDefaultValue(param.ParameterType);
    }

    private static object? ConvertToTargetType(object value, Type targetType)
    {
        try
        {
            var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (underlyingType == typeof(Guid))
            {
                if (value is string guidString && !string.IsNullOrWhiteSpace(guidString))
                    return Guid.Parse(guidString);
                if (value is Guid guid)
                    return guid;
                // If it's a JsonElement (from System.Text.Json), try to get string value
                if (value?.GetType().Name == "JsonElement")
                {
                    var jsonElement = (System.Text.Json.JsonElement)value;
                    if (jsonElement.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        var stringValue = jsonElement.GetString();
                        if (!string.IsNullOrWhiteSpace(stringValue))
                            return Guid.Parse(stringValue);
                    }
                }
            }

            return Convert.ChangeType(value, underlyingType);
        }
        catch
        {
            return GetDefaultValue(targetType);
        }
    }

    private static object? GetDefaultValue(Type type)
    {
        if (type.IsValueType)
        {
            return Activator.CreateInstance(type);
        }
        return null;
    }

    /// <summary>
    /// Get Swagger UI for testing MCP tools
    /// </summary>
    [HttpGet("swagger")]
    public IActionResult GetSwaggerUI()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var swaggerHtml = GenerateSwaggerUI(baseUrl);
        return Content(swaggerHtml, "text/html");
    }

    private string GenerateSwaggerUI(string baseUrl)
    {
        return @$"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <title>MCP Tools API Documentation</title>
    <link rel=""stylesheet"" type=""text/css"" href=""https://unpkg.com/swagger-ui-dist@4.15.5/swagger-ui.css"" />
    <style>
        html {{
            box-sizing: border-box;
            overflow: -moz-scrollbars-vertical;
            overflow-y: scroll;
        }}
        *, *:before, *:after {{
            box-sizing: inherit;
        }}
        body {{
            margin:0;
            background: #fafafa;
        }}
    </style>
</head>
<body>
    <div id=""swagger-ui""></div>
    <script src=""https://unpkg.com/swagger-ui-dist@4.15.5/swagger-ui-bundle.js""></script>
    <script src=""https://unpkg.com/swagger-ui-dist@4.15.5/swagger-ui-standalone-preset.js""></script>
    <script>
        window.onload = function() {{
            const ui = SwaggerUIBundle({{
                url: '{baseUrl}/api/mcp/openapi.json',
                dom_id: '#swagger-ui',
                deepLinking: true,
                presets: [
                    SwaggerUIBundle.presets.apis,
                    SwaggerUIStandalonePreset
                ],
                plugins: [
                    SwaggerUIBundle.plugins.DownloadUrl
                ],
                layout: ""StandaloneLayout""
            }});
        }};
    </script>
</body>
</html>";
    }
}