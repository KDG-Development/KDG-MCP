using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using KDG.MCP.Attributes;

namespace KDG.MCP.Core;

/// <summary>
/// Maps MCP arguments to existing business objects that have MCP property attributes
/// </summary>
public static class McpRequestMapper
{
    /// <summary>
    /// Map MCP arguments to an existing business object of the specified type
    /// </summary>
    /// <typeparam name="T">Request object type</typeparam>
    /// <param name="arguments">MCP tool arguments</param>
    /// <returns>Populated request object</returns>
    public static T MapToRequestObject<T>(Dictionary<string, object?> arguments) where T : new()
    {
        return (T)MapToRequestObject(typeof(T), arguments);
    }
    
    /// <summary>
    /// Map MCP arguments to an existing business object of the specified type
    /// </summary>
    /// <param name="requestType">Request object type</param>
    /// <param name="arguments">MCP tool arguments</param>
    /// <returns>Populated request object</returns>
    public static object MapToRequestObject(Type requestType, Dictionary<string, object?> arguments)
    {
        var instance = Activator.CreateInstance(requestType)
            ?? throw new InvalidOperationException($"Cannot create instance of {requestType.Name}");
        
        // Initialize required nested objects first
        InitializeRequiredNestedObjects(instance, requestType);
        
        // Map properties on this object and its inheritance hierarchy
        MapPropertiesRecursively(instance, requestType, arguments);
        
        return instance;
    }
    
    /// <summary>
    /// Extract MCP parameter metadata from an existing business object type
    /// </summary>
    /// <param name="requestType">Request object type</param>
    /// <returns>Parameter definitions for OpenAPI generation</returns>
    public static List<MCPParameter> ExtractParametersFromRequestType(Type requestType)
    {
        var parameters = new List<MCPParameter>();
        
        // Extract parameters from this type and its inheritance hierarchy
        ExtractParametersRecursively(requestType, parameters);
        
        return parameters;
    }
    
    /// <summary>
    /// Check if a type has MCP property attributes (directly or through inheritance)
    /// </summary>
    /// <param name="type">Type to check</param>
    /// <returns>True if type has any properties with McpProperty attributes</returns>
    public static bool HasMcpProperties(Type type)
    {
        return GetAllPropertiesWithMcpAttributes(type).Any();
    }
    
    private static void InitializeRequiredNestedObjects(object instance, Type currentType)
    {
        var allProperties = new List<PropertyInfo>();
        var typeHierarchy = currentType;
        
        // Get all properties from the inheritance hierarchy
        while (typeHierarchy != null && typeHierarchy != typeof(object))
        {
            allProperties.AddRange(typeHierarchy.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            typeHierarchy = typeHierarchy.BaseType;
        }
        
        foreach (var property in allProperties)
        {
            if (!property.CanWrite) continue;
            
            // Check if this is a required nested object that has MCP properties
            if (HasMcpProperties(property.PropertyType))
            {
                try
                {
                    var nestedInstance = Activator.CreateInstance(property.PropertyType);
                    if (nestedInstance != null)
                    {
                        property.SetValue(instance, nestedInstance);
                        
                        // Apply default values to the newly created nested object
                        ApplyDefaultValues(nestedInstance, property.PropertyType);
                    }
                }
                catch
                {
                    // If we can't create the nested object, continue
                }
            }
        }
    }

    private static void ApplyDefaultValues(object instance, Type currentType)
    {
        // Get all properties with MCP attributes from current type and base types  
        var properties = GetAllPropertiesWithMcpAttributes(currentType);
        
        foreach (var property in properties)
        {
            if (!property.CanWrite) continue;
            
            var mcpProperty = property.GetCustomAttribute<McpPropertyAttribute>();
            if (mcpProperty?.DefaultValue != null)
            {
                try
                {
                    var convertedDefault = ConvertValue(mcpProperty.DefaultValue, property.PropertyType, null);
                    property.SetValue(instance, convertedDefault);
                }
                catch
                {
                    // If we can't set the default value, continue
                }
            }
        }
        
        // Also apply defaults to nested objects
        ApplyDefaultsToNestedObjects(instance, currentType);
    }
    
    private static void ApplyDefaultsToNestedObjects(object instance, Type currentType)
    {
        var allProperties = new List<PropertyInfo>();
        var typeHierarchy = currentType;
        
        // Get all properties from the inheritance hierarchy
        while (typeHierarchy != null && typeHierarchy != typeof(object))
        {
            allProperties.AddRange(typeHierarchy.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            typeHierarchy = typeHierarchy.BaseType;
        }
        
        foreach (var property in allProperties)
        {
            if (!property.CanWrite) continue;
            
            // If this property has MCP properties, apply defaults to it
            if (HasMcpProperties(property.PropertyType))
            {
                var nestedInstance = property.GetValue(instance);
                if (nestedInstance != null)
                {
                    ApplyDefaultValues(nestedInstance, property.PropertyType);
                }
            }
        }
    }

    private static void MapPropertiesRecursively(object instance, Type currentType, Dictionary<string, object?> arguments)
    {
        // Get all properties from current type and base types  
        var properties = GetAllPropertiesWithMcpAttributes(currentType);
        
        foreach (var property in properties)
        {
            if (!property.CanWrite) continue;
            
            var mcpProperty = property.GetCustomAttribute<McpPropertyAttribute>();
            if (mcpProperty == null) continue;
            
            var parameterName = mcpProperty.Name;
            
            if (arguments.TryGetValue(parameterName, out var value))
            {
                try
                {
                    var convertedValue = ConvertValue(value, property.PropertyType, mcpProperty.DefaultValue);
                    property.SetValue(instance, convertedValue);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Failed to set property {property.Name} from parameter {parameterName}: {ex.Message}", ex);
                }
            }
            else if (mcpProperty.DefaultValue != null)
            {
                // Apply default value if parameter not provided
                var convertedDefault = ConvertValue(mcpProperty.DefaultValue, property.PropertyType, null);
                property.SetValue(instance, convertedDefault);
            }
            else if (mcpProperty.Required)
            {
                throw new ArgumentException($"Required parameter '{parameterName}' is missing");
            }
        }
        
        // Also map to nested objects
        MapToNestedObjects(instance, currentType, arguments);
    }
    
    private static void MapToNestedObjects(object instance, Type currentType, Dictionary<string, object?> arguments)
    {
        var allProperties = new List<PropertyInfo>();
        var typeHierarchy = currentType;
        
        // Get all properties from the inheritance hierarchy
        while (typeHierarchy != null && typeHierarchy != typeof(object))
        {
            allProperties.AddRange(typeHierarchy.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            typeHierarchy = typeHierarchy.BaseType;
        }
        
        foreach (var property in allProperties)
        {
            if (!property.CanWrite) continue;
            
            // If this property has MCP properties, map arguments to it
            if (HasMcpProperties(property.PropertyType))
            {
                var nestedInstance = property.GetValue(instance);
                if (nestedInstance != null)
                {
                    MapPropertiesRecursively(nestedInstance, property.PropertyType, arguments);
                }
            }
        }
    }
    
    private static void ExtractParametersRecursively(Type currentType, List<MCPParameter> parameters)
    {
        // Extract parameters from properties with MCP attributes on this type
        var properties = GetAllPropertiesWithMcpAttributes(currentType);
        
        foreach (var property in properties)
        {
            var mcpProperty = property.GetCustomAttribute<McpPropertyAttribute>();
            if (mcpProperty == null) continue;
            
            var parameter = new MCPParameter
            {
                Name = mcpProperty.Name,
                Description = mcpProperty.Description,
                Required = mcpProperty.Required,
                DefaultValue = mcpProperty.DefaultValue,
                Type = MapTypeToOpenApiType(property.PropertyType)
            };
            
            parameters.Add(parameter);
        }
        
        // Also extract parameters from nested objects
        ExtractParametersFromNestedObjects(currentType, parameters);
    }
    
    private static void ExtractParametersFromNestedObjects(Type currentType, List<MCPParameter> parameters)
    {
        var allProperties = new List<PropertyInfo>();
        var typeHierarchy = currentType;
        
        // Get all properties from the inheritance hierarchy
        while (typeHierarchy != null && typeHierarchy != typeof(object))
        {
            allProperties.AddRange(typeHierarchy.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            typeHierarchy = typeHierarchy.BaseType;
        }
        
        foreach (var property in allProperties)
        {
            // If this property type has MCP properties, extract them
            if (HasMcpProperties(property.PropertyType))
            {
                ExtractParametersRecursively(property.PropertyType, parameters);
            }
        }
    }
    
    private static IEnumerable<PropertyInfo> GetAllPropertiesWithMcpAttributes(Type type)
    {
        var properties = new List<PropertyInfo>();
        var currentType = type;
        
        while (currentType != null && currentType != typeof(object))
        {
            var typeProperties = currentType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.GetCustomAttribute<McpPropertyAttribute>() != null);
            
            properties.AddRange(typeProperties);
            currentType = currentType.BaseType;
        }
        
        return properties;
    }
    
    private static object? ConvertValue(object? value, Type targetType, object? defaultValue)
    {
        if (value == null)
            return defaultValue;
        
        // Handle JsonElement from System.Text.Json (common in MCP)
        if (value is JsonElement jsonElement)
        {
            return JsonElementToType(jsonElement, targetType, defaultValue);
        }
        
        // Handle direct type match
        if (targetType.IsAssignableFrom(value.GetType()))
        {
            return value;
        }
        
        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        
        // Handle string conversion
        if (underlyingType == typeof(string))
        {
            return value.ToString();
        }
        
        // Handle numeric and other conversions
        try
        {
            if (underlyingType == typeof(int))
                return Convert.ToInt32(value);
            if (underlyingType == typeof(long))
                return Convert.ToInt64(value);
            if (underlyingType == typeof(double))
                return Convert.ToDouble(value);
            if (underlyingType == typeof(decimal))
                return Convert.ToDecimal(value);
            if (underlyingType == typeof(bool))
                return Convert.ToBoolean(value);
            if (underlyingType == typeof(DateTime))
                return Convert.ToDateTime(value);
            
            // Handle enum conversions
            if (underlyingType.IsEnum)
                return Enum.Parse(underlyingType, value.ToString()!);
            
            // Fallback to Convert.ChangeType
            return Convert.ChangeType(value, underlyingType);
        }
        catch
        {
            return defaultValue;
        }
    }
    
    private static object? JsonElementToType(JsonElement element, Type targetType, object? defaultValue)
    {
        try
        {
            var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            
            if (underlyingType == typeof(string))
                return element.GetString();
            if (underlyingType == typeof(int))
                return element.GetInt32();
            if (underlyingType == typeof(long))
                return element.GetInt64();
            if (underlyingType == typeof(double))
                return element.GetDouble();
            if (underlyingType == typeof(decimal))
                return element.GetDecimal();
            if (underlyingType == typeof(bool))
                return element.GetBoolean();
            if (underlyingType == typeof(DateTime))
                return element.GetDateTime();
            
            return defaultValue;
        }
        catch
        {
            return defaultValue;
        }
    }
    
    private static string MapTypeToOpenApiType(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        
        if (underlyingType == typeof(string))
            return "string";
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
}

/// <summary>
/// MCP tool parameter information for OpenAPI generation
/// </summary>
public class MCPParameter
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Required { get; set; }
    public object? DefaultValue { get; set; }
}