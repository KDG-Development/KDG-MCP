using KDG.MCP.Authentication.Interfaces;
using KDG.MCP.Authentication.Middleware;
using KDG.MCP.Authentication.Providers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KDG.MCP.Authentication.Extensions;

/// <summary>
/// Extension methods for configuring MCP authentication
/// </summary>
public static class MCPAuthenticationExtensions
{
    /// <summary>
    /// Add MCP authentication using the specified token validator and authorization provider
    /// </summary>
    /// <typeparam name="TTokenValidator">Token validator implementation</typeparam>
    /// <typeparam name="TAuthorizationProvider">Authorization provider implementation</typeparam>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMCPAuthentication<TTokenValidator, TAuthorizationProvider>(
        this IServiceCollection services)
        where TTokenValidator : class, IMCPTokenValidator
        where TAuthorizationProvider : class, IMCPAuthorizationProvider
    {
        // Register core authentication interfaces
        services.AddScoped<IMCPTokenValidator, TTokenValidator>();
        services.AddScoped<IMCPAuthorizationProvider, TAuthorizationProvider>();
        
        return services;
    }

    /// <summary>
    /// Add MCP authentication using base providers that must be implemented by the consumer
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>MCP authentication builder for further configuration</returns>
    public static IMCPAuthenticationBuilder AddMCPAuthentication(this IServiceCollection services)
    {
        return new MCPAuthenticationBuilder(services);
    }

    /// <summary>
    /// Use MCP authentication middleware in the request pipeline
    /// </summary>
    /// <param name="app">Application builder</param>
    /// <returns>Application builder for chaining</returns>
    public static IApplicationBuilder UseMCPAuthentication(this IApplicationBuilder app)
    {
        return app.UseMiddleware<MCPAuthenticationMiddleware>();
    }
}

/// <summary>
/// Builder for configuring MCP authentication
/// </summary>
public interface IMCPAuthenticationBuilder
{
    /// <summary>
    /// Service collection being configured
    /// </summary>
    IServiceCollection Services { get; }

    /// <summary>
    /// Use a custom token validator implementation
    /// </summary>
    /// <typeparam name="T">Token validator type</typeparam>
    /// <returns>Builder for chaining</returns>
    IMCPAuthenticationBuilder WithTokenValidator<T>() where T : class, IMCPTokenValidator;

    /// <summary>
    /// Use a custom authorization provider implementation
    /// </summary>
    /// <typeparam name="T">Authorization provider type</typeparam>
    /// <returns>Builder for chaining</returns>
    IMCPAuthenticationBuilder WithAuthorizationProvider<T>() where T : class, IMCPAuthorizationProvider;

    /// <summary>
    /// Use base token validator that consumer must inherit from
    /// </summary>
    /// <typeparam name="T">Token validator implementation that inherits from BaseTokenValidator</typeparam>
    /// <returns>Builder for chaining</returns>
    IMCPAuthenticationBuilder WithBaseTokenValidator<T>() where T : BaseTokenValidator;

    /// <summary>
    /// Use base authorization provider that consumer must inherit from
    /// </summary>
    /// <typeparam name="T">Authorization provider implementation that inherits from BaseAuthorizationProvider</typeparam>
    /// <returns>Builder for chaining</returns>
    IMCPAuthenticationBuilder WithBaseAuthorizationProvider<T>() where T : BaseAuthorizationProvider;
}

/// <summary>
/// Default implementation of MCP authentication builder
/// </summary>
internal class MCPAuthenticationBuilder : IMCPAuthenticationBuilder
{
    public IServiceCollection Services { get; }

    public MCPAuthenticationBuilder(IServiceCollection services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
    }

    public IMCPAuthenticationBuilder WithTokenValidator<T>() where T : class, IMCPTokenValidator
    {
        Services.AddScoped<IMCPTokenValidator, T>();
        return this;
    }

    public IMCPAuthenticationBuilder WithAuthorizationProvider<T>() where T : class, IMCPAuthorizationProvider
    {
        Services.AddScoped<IMCPAuthorizationProvider, T>();
        return this;
    }

    public IMCPAuthenticationBuilder WithBaseTokenValidator<T>() where T : BaseTokenValidator
    {
        Services.AddScoped<IMCPTokenValidator, T>();
        Services.AddScoped<T>();
        return this;
    }

    public IMCPAuthenticationBuilder WithBaseAuthorizationProvider<T>() where T : BaseAuthorizationProvider
    {
        Services.AddScoped<IMCPAuthorizationProvider, T>();
        Services.AddScoped<T>();
        return this;
    }
}