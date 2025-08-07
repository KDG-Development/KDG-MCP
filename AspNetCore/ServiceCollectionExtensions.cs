using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;
using System.Reflection;
using KDG.MCP.OpenAPI;
using KDG.MCP.Authentication.Extensions;

namespace KDG.MCP.AspNetCore;

/// <summary>
/// Extension methods to easily add KDG MCP framework to ASP.NET Core applications
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Add KDG MCP framework with sensible defaults for ASP.NET Core applications
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="description">OpenAPI description (defaults to auto-generated description)</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddKDGMCP(
        this IServiceCollection services, 
        string? description = null)
    {
        // Use the official Microsoft MCP SDK as foundation
        services.AddMcpServer()
            .WithHttpTransport()        // Enable HTTP transport for web applications
            .WithToolsFromAssembly();   // Auto-discover tools
            
        // Add KDG-specific services and configuration
        services.Configure<McpServerOptions>(options =>
        {
            // Get framework version from assembly - fail if we can't determine it
            var frameworkVersion = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
                ?? throw new InvalidOperationException("Unable to determine KDG.MCP framework version from assembly metadata");
                
            // Get application name from entry assembly - fail if we can't determine it
            var entryAssembly = Assembly.GetEntryAssembly() 
                ?? throw new InvalidOperationException("Unable to determine entry assembly for application name");
            var applicationName = entryAssembly.GetName().Name 
                ?? throw new InvalidOperationException("Entry assembly does not have a valid name");
            var defaultServerName = $"{applicationName} MCP Server";
                
            options.ServerInfo = new ModelContextProtocol.Protocol.Implementation
            {
                Name = defaultServerName,
                Version = frameworkVersion
            };
        });
        
        // Configure KDG-specific options
        services.Configure<KDGMCPOptions>(options =>
        {
            options.Description = description ?? "Auto-generated OpenAPI from MCP tools";
        });
        
        // Add OpenAPI controller for dynamic documentation generation
        services.AddControllers()
            .AddApplicationPart(typeof(MCPOpenAPIController).Assembly);
        
        return services;
    }

    /// <summary>
    /// Add KDG MCP framework with authentication support
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configureAuthentication">Authentication configuration action</param>
    /// <param name="description">OpenAPI description (defaults to auto-generated description)</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddKDGMCP(
        this IServiceCollection services,
        Action<IMCPAuthenticationBuilder> configureAuthentication,
        string? description = null)
    {
        // Add base MCP services
        services.AddKDGMCP(description);
        
        // Add authentication services
        var authBuilder = services.AddMCPAuthentication();
        configureAuthentication(authBuilder);
        
        return services;
    }
    
    /// <summary>
    /// Add KDG MCP framework with hosted service for background operation
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="description">OpenAPI description (defaults to auto-generated description)</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddKDGMCPHostedService(
        this IServiceCollection services,
        string? description = null)
    {
        services.AddKDGMCP(description);
        
        // Add hosted service for background MCP server
        services.AddHostedService<MCPHostedService>();
        
        return services;
    }

    /// <summary>
    /// Add KDG MCP framework with hosted service and authentication support
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configureAuthentication">Authentication configuration action</param>
    /// <param name="description">OpenAPI description (defaults to auto-generated description)</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddKDGMCPHostedService(
        this IServiceCollection services,
        Action<IMCPAuthenticationBuilder> configureAuthentication,
        string? description = null)
    {
        services.AddKDGMCP(configureAuthentication, description);
        
        // Add hosted service for background MCP server
        services.AddHostedService<MCPHostedService>();
        
        return services;
    }
}

/// <summary>
/// Hosted service to run MCP server in background for console applications
/// </summary>
public class MCPHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    
    public MCPHostedService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // This would be used for console applications that need to run MCP server
        // For ASP.NET Core, the HTTP transport handles this automatically
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}

/// <summary>
/// Configuration options for KDG MCP framework
/// </summary>
public class KDGMCPOptions
{
    /// <summary>
    /// OpenAPI description for the generated specification
    /// </summary>
    public string Description { get; set; } = "Auto-generated OpenAPI from MCP tools";
}