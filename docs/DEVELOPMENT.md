# Development Guide

## Prerequisites

- .NET 8.0 SDK
- Visual Studio 2022 or VS Code with C# extension
- Git

## Getting Started

### 1. Clone and Setup

```bash
git clone https://github.com/KDG-Development/KDG-MCP.git
cd KDG-MCP
dotnet restore
```

### 2. Build Project

```bash
# Debug build
dotnet build

# Release build
dotnet build --configuration Release
```

### 3. Run Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

## Local Development Workflow

### Testing Changes Locally

**Use project references for local development:**

1. **Create test project:**
   ```bash
   mkdir test-app
   cd test-app
   dotnet new webapi
   ```

2. **Add project reference to test project's `.csproj`:**
   ```xml
   <ItemGroup>
     <ProjectReference Include="../KDG.MCP.csproj" />
   </ItemGroup>
   ```

3. **Configure MCP in test project's `Program.cs`:**
   ```csharp
   using KDG.MCP;
   
   var builder = WebApplication.CreateBuilder(args);
   
   builder.Services.AddControllers();
   builder.Services.AddKDGMCP("Test MCP integration");
   
   var app = builder.Build();
   
   app.UseHttpsRedirection();
   app.MapMcp();
   app.MapControllers();
   
   app.Run();
   ```

4. **Build and test:**
   ```bash
   dotnet build
   dotnet run
   ```

### Hot Reload Development

**Project references enable automatic hot reload:**

1. **Start with watch mode in your test project:**
   ```bash
   dotnet watch run
   ```

2. **Make changes to KDG.MCP source code**

3. **Changes automatically rebuild and reload** - no manual intervention needed

**This is the fastest development workflow for library changes.**

## Package Development

### Version Management

- **Development versions:** Use `--version-suffix` for local testing
- **Release versions:** Update `Version` in `KDG.MCP.csproj`
- **Pre-release:** Use semantic versioning with suffixes (e.g., `1.1.0-beta.1`)

### Building Packages

**For NuGet distribution only (not needed for local development):**

```bash
# Release package
dotnet pack --configuration Release --output ./packages

# Pre-release package
dotnet pack --configuration Release --output ./packages -p:Version=1.1.0-beta.1

# Development package (if needed for external testing)
./build-dev.sh          # Git Bash/Linux/macOS
.\build-dev.ps1         # PowerShell
```

**Note:** For local development, use project references instead of packages.

### Package Validation

```bash
# Install validation tools
dotnet tool install -g Microsoft.DotNet.PackageValidation.Cli

# Validate package
dotnet package-validation packages/KDG.MCP.1.0.0.nupkg
```

## Testing Integration

### Manual Testing

1. **Create test ASP.NET Core app:**
   ```bash
   dotnet new webapi -n TestApp
   cd TestApp
   ```

2. **Add KDG.MCP project reference to `.csproj`:**
   ```xml
   <ProjectReference Include="../KDG.MCP/KDG.MCP.csproj" />
   ```

3. **Configure in Program.cs:**
   ```csharp
   builder.Services.AddKDGMCP("Test MCP integration");
   app.MapMcp();
   ```

4. **Test endpoints:**
   - MCP Server: `POST /message`
   - OpenAPI: `GET /api/mcp/openapi.json`
   - Swagger UI: `GET /api/mcp/swagger`

### Automated Testing

Create integration tests in separate test project:

```bash
dotnet new xunit -n KDG.MCP.IntegrationTests
cd KDG.MCP.IntegrationTests
dotnet add reference ../KDG.MCP.csproj
dotnet add package Microsoft.AspNetCore.Mvc.Testing
```

## Debugging

### Enable Debug Symbols

Ensure `KDG.MCP.csproj` includes:
```xml
<PropertyGroup>
  <IncludeSymbols>true</IncludeSymbols>
  <SymbolPackageFormat>snupkg</SymbolPackageFormat>
</PropertyGroup>
```

### Debug Package Consumer

1. **Enable source link debugging in test app:**
   ```xml
   <PropertyGroup>
     <DebugType>portable</DebugType>
     <DebugSymbols>true</DebugSymbols>
   </PropertyGroup>
   ```

2. **Use local symbols:**
   ```bash
   dotnet add package KDG.MCP --source local-kdg-mcp
   # Symbols automatically included from .snupkg
   ```

## Contributing

### Code Style

- Follow .NET coding conventions
- Use nullable reference types
- Include XML documentation for public APIs
- Maintain async/await patterns consistently

### Pull Request Process

1. Create feature branch from `main`
2. Implement changes with tests
3. Update documentation
4. Verify package builds successfully
5. Submit PR with clear description

### Release Process

1. **Update version in .csproj**
2. **Update CHANGELOG.md**
3. **Create release tag:**
   ```bash
   git tag -a v1.0.0 -m "Release version 1.0.0"
   git push origin v1.0.0
   ```
4. **Build and publish package:**
   ```bash
   dotnet pack --configuration Release
   dotnet nuget push packages/KDG.MCP.1.0.0.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   ```

## Troubleshooting

### Common Issues

**Package not found:**
- Verify local source is added: `dotnet nuget list source`
- Clear NuGet cache: `dotnet nuget locals all --clear`

**Build errors:**
- Restore packages: `dotnet restore`
- Clean build: `dotnet clean && dotnet build`

**Symbol debugging not working:**
- Ensure .snupkg is published alongside .nupkg
- Enable source link in debugging settings
