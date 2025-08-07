using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Text;
using KDG.MCP.Core;
using System.Linq;

namespace KDG.MCP.OpenAPI;

/// <summary>
/// Generates OpenAPI specifications from MCP tools by analyzing repository methods
/// </summary>
public class DynamicOpenAPIGenerator
{
    private readonly string _serverName;
    private readonly string _version;
    private readonly string _baseUrl;
    private readonly string _description;
    private readonly bool _includeAuthentication;

    public DynamicOpenAPIGenerator(string serverName, string version, string baseUrl, string description, bool includeAuthentication = false)
    {
        _serverName = serverName;
        _version = version;
        _baseUrl = baseUrl;
        _description = description;
        _includeAuthentication = includeAuthentication;
    }

    /// <summary>
    /// Generate OpenAPI YAML document from actual MCP tools
    /// </summary>
    public string GenerateOpenApiYaml()
    {
        var tools = DiscoverMCPTools();
        var yaml = new StringBuilder();

        // OpenAPI header
        yaml.AppendLine("openapi: 3.0.1");
        yaml.AppendLine("info:");
        yaml.AppendLine($"  title: {_serverName}");
        yaml.AppendLine($"  version: {_version}");
        yaml.AppendLine($"  description: {_description}");
        yaml.AppendLine("servers:");
        yaml.AppendLine($"- url: {_baseUrl}");
        yaml.AppendLine("  description: MCP Server");
        yaml.AppendLine();

        // Paths section
        yaml.AppendLine("paths:");
        
        foreach (var tool in tools)
        {
            GenerateToolPath(yaml, tool);
        }

        // Components section
        yaml.AppendLine("components:");
        yaml.AppendLine("  schemas:");
        yaml.AppendLine("    MCPError:");
        yaml.AppendLine("      type: object");
        yaml.AppendLine("      properties:");
        yaml.AppendLine("        error:");
        yaml.AppendLine("          type: string");
        yaml.AppendLine("        details:");
        yaml.AppendLine("          type: string");

        if (_includeAuthentication)
        {
            yaml.AppendLine("  securitySchemes:");
            yaml.AppendLine("    oauth2:");
            yaml.AppendLine("      type: oauth2");
            yaml.AppendLine("      description: OAuth 2.0 authentication for Microsoft Copilot Studio");
            yaml.AppendLine("      flows:");
            yaml.AppendLine("        clientCredentials:");
            yaml.AppendLine("          tokenUrl: https://login.microsoftonline.com/{tenant}/oauth2/v2.0/token");
            yaml.AppendLine("          scopes:");
            yaml.AppendLine("            api://default: Default access scope");
            yaml.AppendLine("    bearer:");
            yaml.AppendLine("      type: http");
            yaml.AppendLine("      scheme: bearer");
            yaml.AppendLine("      bearerFormat: JWT");
            yaml.AppendLine("      description: Bearer token authentication");
        }

        return yaml.ToString();
    }

    /// <summary>
    /// Generate OpenAPI JSON document from actual MCP tools
    /// </summary>
    public string GenerateOpenApiJson()
    {
        var tools = DiscoverMCPTools();
        
        var doc = new
        {
            openapi = "3.0.1",
            info = new
            {
                title = _serverName,
                version = _version,
                description = _description
            },
            servers = new[]
            {
                new { url = _baseUrl, description = "MCP Server" }
            },
            paths = tools.ToDictionary(
                tool => $"/api/mcp/tools/{tool.Name.ToLowerInvariant()}",
                tool => new
                {
                    post = new
                    {
                        summary = tool.Name,
                        description = tool.Description,
                        operationId = tool.Name,
                        requestBody = new
                        {
                            required = true,
                            content = new
                            {
                                applicationJson = new
                                {
                                    schema = GenerateRequestSchema(tool)
                                }
                            }
                        },
                        responses = new
                        {
                            success = new
                            {
                                description = "Successful response",
                                content = new
                                {
                                    applicationJson = new
                                    {
                                        schema = new
                                        {
                                            type = "object",
                                            description = "Tool execution result"
                                        }
                                    }
                                }
                            },
                            unauthorized = new
                            {
                                description = "Unauthorized",
                                content = new
                                {
                                    applicationJson = new
                                    {
                                        schema = new { @ref = "#/components/schemas/MCPError" }
                                    }
                                }
                            },
                            forbidden = new
                            {
                                description = "Forbidden",
                                content = new
                                {
                                    applicationJson = new
                                    {
                                        schema = new { @ref = "#/components/schemas/MCPError" }
                                    }
                                }
                            },
                            badRequest = new
                            {
                                description = "Bad request",
                                content = new
                                {
                                    applicationJson = new
                                    {
                                        schema = new { @ref = "#/components/schemas/MCPError" }
                                    }
                                }
                            }
                        },
                        tags = new[] { "MCP Tools" },
                        security = _includeAuthentication ? new[]
                        {
                            new Dictionary<string, object[]>
                            {
                                { "bearer", new object[] { } }
                            }
                        } : null
                    }
                }
            ),
            components = CreateComponents()
        };

        return JsonSerializer.Serialize(doc, new JsonSerializerOptions 
        { 
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private object CreateComponents()
    {
        var components = new Dictionary<string, object>
        {
            ["schemas"] = new
            {
                MCPError = new
                {
                    type = "object",
                    properties = new
                    {
                        error = new { type = "string" },
                        details = new { type = "string" }
                    }
                }
            }
        };

        if (_includeAuthentication)
        {
            components["securitySchemes"] = new
            {
                oauth2 = new
                {
                    type = "oauth2",
                    description = "OAuth 2.0 authentication for Microsoft Copilot Studio",
                    flows = new
                    {
                        clientCredentials = new
                        {
                            tokenUrl = "https://login.microsoftonline.com/{tenant}/oauth2/v2.0/token",
                            scopes = new Dictionary<string, string>
                            {
                                ["api://default"] = "Default access scope"
                            }
                        }
                    }
                },
                bearer = new
                {
                    type = "http",
                    scheme = "bearer",
                    bearerFormat = "JWT",
                    description = "Bearer token authentication"
                }
            };
        }

        return components;
    }

    private List<MCPTool> DiscoverMCPTools()
    {
        var tools = new List<MCPTool>();
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

        foreach (var assembly in assemblies)
        {
            try
            {
                var types = assembly.GetTypes()
                    .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() != null);

                foreach (var type in types)
                {
                    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() != null);

                    foreach (var method in methods)
                    {
                        var descriptionAttribute = method.GetCustomAttribute<DescriptionAttribute>();
                        
                        var tool = new MCPTool
                        {
                            Name = method.Name,
                            Description = descriptionAttribute?.Description ?? $"Execute {method.Name}",
                            Method = method,
                            Parameters = ExtractParametersFromMethod(method)
                        };

                        tools.Add(tool);
                    }
                }
            }
            catch (ReflectionTypeLoadException)
            {
                // Skip assemblies that can't be loaded
                continue;
            }
        }

        return tools;
    }

    private List<MCPParameter> ExtractParametersFromMethod(MethodInfo mcpMethod)
    {
        var parameters = new List<MCPParameter>();
        
        try
        {
            var mcpParameters = mcpMethod.GetParameters();
            
            // FIRST: Check for existing business objects with MCP properties (new approach)
            foreach (var param in mcpParameters)
            {
                if (McpRequestMapper.HasMcpProperties(param.ParameterType))
                {
                    // Use existing business object with MCP property attributes
                    var requestObjectParams = McpRequestMapper.ExtractParametersFromRequestType(param.ParameterType);
                    // Convert Core.MCPParameter to OpenAPI.MCPParameter
                    foreach (var coreParam in requestObjectParams)
                    {
                        parameters.Add(new MCPParameter
                        {
                            Name = coreParam.Name,
                            Type = coreParam.Type,
                            Description = coreParam.Description,
                            Required = coreParam.Required,
                            DefaultValue = coreParam.DefaultValue
                        });
                    }
                }
                else if (IsSimpleParameterType(param.ParameterType) && !IsServiceDependency(param.ParameterType))
                {
                    // Add simple parameter types directly
                    parameters.Add(new MCPParameter
                    {
                        Name = param.Name ?? "parameter",
                        Type = MapTypeToOpenApiType(param.ParameterType),
                        Description = $"{param.ParameterType.Name} parameter",
                        Required = !param.HasDefaultValue && !IsNullableType(param.ParameterType),
                        DefaultValue = param.HasDefaultValue ? param.DefaultValue : null
                    });
                }
            }

            // If we found any parameters, return them
            if (parameters.Any())
            {
                return parameters;
            }
        }
        catch
        {
            // If analysis fails, provide generic schema
        }

        // If no MCP properties found, provide generic schema
        parameters.Add(new MCPParameter
        {
            Name = "arguments",
            Type = "object",
            Description = "Tool arguments - add [McpProperty] attributes to request object parameters",
            Required = false
        });

        return parameters;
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

    private static bool IsServiceDependency(Type type)
    {
        // These are typically service dependencies resolved from DI container
        return type.IsInterface ||
               type.IsClass && !IsSimpleParameterType(type) && type != typeof(string);
    }

    private static bool IsNullableType(Type type)
    {
        return !type.IsValueType || Nullable.GetUnderlyingType(type) != null;
    }

    private static string MapTypeToOpenApiType(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        
        if (underlyingType == typeof(string))
            return "string";
        if (underlyingType == typeof(Guid))
            return "string"; // GUID as string
        if (underlyingType == typeof(int) || underlyingType == typeof(long))
            return "integer";
        if (underlyingType == typeof(double) || underlyingType == typeof(decimal) || underlyingType == typeof(float))
            return "number";
        if (underlyingType == typeof(bool))
            return "boolean";
        if (underlyingType == typeof(DateTime))
            return "string"; // DateTime as ISO string
        if (underlyingType.IsEnum)
            return "string"; // Enum as string
        
        return "object";
    }





    private object GenerateRequestSchema(MCPTool tool)
    {
        var properties = new Dictionary<string, object>();
        var example = new Dictionary<string, object>();
        
        foreach (var param in tool.Parameters)
        {
            var property = new Dictionary<string, object>
            {
                ["type"] = param.Type,
                ["description"] = param.Description
            };
            
            if (param.DefaultValue != null)
            {
                property["default"] = param.DefaultValue;
                example[param.Name] = param.DefaultValue;
            }
            else
            {
                example[param.Name] = param.Type;
            }
            
            properties[param.Name] = property;
        }

        var requiredProps = tool.Parameters.Where(p => p.Required).Select(p => p.Name).ToArray();
        
        var schema = new Dictionary<string, object>
        {
            ["type"] = "object",
            ["description"] = $"Arguments for {tool.Name} tool",
            ["properties"] = properties,
            ["additionalProperties"] = true,
            ["example"] = example
        };
        
        if (requiredProps.Any())
        {
            schema["required"] = requiredProps;
        }
        
        return schema;
    }

    private void GenerateToolPath(StringBuilder yaml, MCPTool tool)
    {
        yaml.AppendLine($"  /api/mcp/tools/{tool.Name.ToLowerInvariant()}:");
        yaml.AppendLine("    post:");
        yaml.AppendLine($"      summary: {tool.Name}");
        yaml.AppendLine($"      description: {EscapeYamlString(tool.Description)}");
        yaml.AppendLine($"      operationId: {tool.Name}");
        yaml.AppendLine("      requestBody:");
        yaml.AppendLine("        required: true");
        yaml.AppendLine("        content:");
        yaml.AppendLine("          application/json:");
        yaml.AppendLine("            schema:");
        yaml.AppendLine("              type: object");
        yaml.AppendLine($"              description: Arguments for {tool.Name} tool");
        
        // Add required parameters array
        var requiredParams = tool.Parameters.Where(p => p.Required).ToList();
        if (requiredParams.Any())
        {
            yaml.AppendLine("              required:");
            foreach (var param in requiredParams)
            {
                yaml.AppendLine($"                - {param.Name}");
            }
        }
        
        // Add properties
        if (tool.Parameters.Any())
        {
            yaml.AppendLine("              properties:");
            foreach (var param in tool.Parameters)
            {
                yaml.AppendLine($"                {param.Name}:");
                yaml.AppendLine($"                  type: {param.Type}");
                yaml.AppendLine($"                  description: {EscapeYamlString(param.Description)}");
                if (param.DefaultValue != null)
                {
                    yaml.AppendLine($"                  default: {FormatYamlValue(param.DefaultValue)}");
                }
            }
        }
        
        yaml.AppendLine("              additionalProperties: true");
        
        // Add example
        if (tool.Parameters.Any())
        {
            yaml.AppendLine("              example:");
            foreach (var param in tool.Parameters)
            {
                if (param.DefaultValue != null)
                {
                    yaml.AppendLine($"                {param.Name}: {FormatYamlValue(param.DefaultValue)}");
                }
                else
                {
                    yaml.AppendLine($"                {param.Name}: {GetExampleValue(param.Type)}");
                }
            }
        }
        
        yaml.AppendLine("      responses:");
        yaml.AppendLine("        '200':");
        yaml.AppendLine("          description: Successful response");
        yaml.AppendLine("          content:");
        yaml.AppendLine("            application/json:");
        yaml.AppendLine("              schema:");
        yaml.AppendLine("                type: object");
        yaml.AppendLine("                description: Tool execution result");
        
        if (_includeAuthentication)
        {
            yaml.AppendLine("        '401':");
            yaml.AppendLine("          description: Unauthorized");
            yaml.AppendLine("          content:");
            yaml.AppendLine("            application/json:");
            yaml.AppendLine("              schema:");
            yaml.AppendLine("                $ref: '#/components/schemas/MCPError'");
            yaml.AppendLine("        '403':");
            yaml.AppendLine("          description: Forbidden");
            yaml.AppendLine("          content:");
            yaml.AppendLine("            application/json:");
            yaml.AppendLine("              schema:");
            yaml.AppendLine("                $ref: '#/components/schemas/MCPError'");
        }
        
        yaml.AppendLine("        '400':");
        yaml.AppendLine("          description: Bad request");
        yaml.AppendLine("          content:");
        yaml.AppendLine("            application/json:");
        yaml.AppendLine("              schema:");
        yaml.AppendLine("                $ref: '#/components/schemas/MCPError'");
        
        if (_includeAuthentication)
        {
            yaml.AppendLine("      security:");
            yaml.AppendLine("        - bearer: []");
        }
        
        yaml.AppendLine("      tags:");
        yaml.AppendLine("        - MCP Tools");
        yaml.AppendLine();
    }

    private string FormatYamlValue(object value)
    {
        if (value is string str)
            return $"\"{str}\"";
        return value.ToString() ?? "null";
    }

    private string EscapeYamlString(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        // Replace problematic characters that can break YAML parsing
        return input
            .Replace(":", " -")  // Replace colons with dashes
            .Replace("{", "(")   // Replace curly braces with parentheses
            .Replace("}", ")")
            .Replace("\"", "'"); // Replace double quotes with single quotes
    }

    private string GetExampleValue(string type)
    {
        return type.ToLowerInvariant() switch
        {
            "string" => "\"string\"",
            "integer" or "int" => "0",
            "boolean" or "bool" => "true",
            "number" or "decimal" or "double" or "float" => "0.0",
            "array" => "[]",
            "object" => "{}",
            _ => "\"string\""
        };
    }
}

/// <summary>
/// MCP tool information
/// </summary>
public class MCPTool
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MethodInfo Method { get; set; } = null!;
    public List<MCPParameter> Parameters { get; set; } = new();
}

/// <summary>
/// MCP tool parameter information
/// </summary>
public class MCPParameter
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Required { get; set; }
    public object? DefaultValue { get; set; }
}