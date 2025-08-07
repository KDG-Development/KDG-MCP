using System;

namespace KDG.MCP.Attributes;

/// <summary>
/// Attribute to define MCP parameter metadata for existing request object properties
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class McpPropertyAttribute : Attribute
{
    /// <summary>
    /// Parameter name as exposed to MCP clients
    /// </summary>
    public string Name { get; }
    
    /// <summary>
    /// Human-readable description of the parameter
    /// </summary>
    public string Description { get; }
    
    /// <summary>
    /// Whether this parameter is required
    /// </summary>
    public bool Required { get; set; } = false;
    
    /// <summary>
    /// Default value for the parameter if not provided
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Initialize MCP property attribute
    /// </summary>
    /// <param name="name">Parameter name as exposed to MCP clients</param>
    /// <param name="description">Human-readable description</param>
    public McpPropertyAttribute(string name, string description)
    {
        Name = name;
        Description = description;
    }
}