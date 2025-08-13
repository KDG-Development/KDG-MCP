# Package Management Guide

## Overview

KDG.MCP is distributed as a NuGet package with complete metadata, MIT licensing, and symbol support for debugging.

## Package Structure

```
KDG.MCP.1.0.0.nupkg
├── lib/net8.0/
│   ├── KDG.MCP.dll
│   └── KDG.MCP.xml (API documentation)
├── README.md
└── Package metadata (license, description, etc.)

KDG.MCP.1.0.0.snupkg (symbols)
├── lib/net8.0/
│   └── KDG.MCP.pdb
└── src/ (source files for debugging)
```

## Building Packages

### Development Builds

For local testing and development:

```bash
# Build with debug symbols
dotnet pack --configuration Debug --output ./packages

# Build with version suffix for testing
dotnet pack --configuration Debug --output ./packages --version-suffix dev-$(date +%Y%m%d%H%M%S)
```

### Release Builds

For production releases:

```bash
# Standard release build
dotnet pack --configuration Release --output ./packages

# Pre-release with suffix
dotnet pack --configuration Release --output ./packages --version-suffix beta.1
```

### Build Configuration

Package metadata is defined in `KDG.MCP.csproj`:

```xml
<PropertyGroup>
  <!-- Package Identity -->
  <PackageId>KDG.MCP</PackageId>
  <Version>1.0.0</Version>
  <Authors>KDG Development</Authors>
  
  <!-- Package Description -->
  <Description>Model Context Protocol (MCP) framework for exposing ASP.NET Core application functionality to AI agents like Microsoft Copilot Studio</Description>
  <PackageTags>mcp;ai;copilot-studio;aspnetcore;model-context-protocol</PackageTags>
  
  <!-- Licensing -->
  <PackageLicenseExpression>MIT</PackageLicenseExpression>
  <Copyright>Copyright (c) 2025 KDG Development</Copyright>
  
  <!-- Repository Information -->
  <PackageProjectUrl>https://github.com/KDG-Development/KDG.MCP</PackageProjectUrl>
  <RepositoryUrl>https://github.com/KDG-Development/KDG-MCP</RepositoryUrl>
  <RepositoryType>git</RepositoryType>
  
  <!-- Package Content -->
  <PackageReadmeFile>README.md</PackageReadmeFile>
  <PackageReleaseNotes>Initial release: MCP framework for ASP.NET Core with authentication support for Microsoft Copilot Studio integration</PackageReleaseNotes>
  
  <!-- Symbol Package Configuration -->
  <IncludeSymbols>true</IncludeSymbols>
  <SymbolPackageFormat>snupkg</SymbolPackageFormat>
  <GeneratePackageOnBuild>false</GeneratePackageOnBuild>
</PropertyGroup>
```

## Publishing Workflow

### Prerequisites

1. **NuGet.org account** with API key
2. **Repository tagged** with version number
3. **Clean build** with no errors or warnings

### Publishing Steps

1. **Verify package contents:**
   ```bash
   # Extract and inspect package
   unzip -l packages/KDG.MCP.1.0.0.nupkg
   ```

2. **Test package locally:**
   ```bash
   # Add local source
   dotnet nuget add source ./packages --name local-test
   
   # Install in test project
   dotnet add package KDG.MCP --source local-test
   ```

3. **Publish to NuGet.org:**
   ```bash
   dotnet nuget push packages/KDG.MCP.1.0.0.nupkg \
     --api-key <your-api-key> \
     --source https://api.nuget.org/v3/index.json
   ```

4. **Verify publication:**
   - Check package appears on NuGet.org
   - Test installation from NuGet.org
   - Verify symbol package uploaded

### API Key Management

Store API key securely:

```bash
# Set API key (one-time setup)
dotnet nuget setapikey <your-api-key> --source https://api.nuget.org/v3/index.json

# Then publish without specifying key
dotnet nuget push packages/KDG.MCP.1.0.0.nupkg --source https://api.nuget.org/v3/index.json
```

## Version Management

### Semantic Versioning

Follow [SemVer 2.0.0](https://semver.org/):

- **Major** (X.0.0): Breaking changes
- **Minor** (1.X.0): New features, backward compatible
- **Patch** (1.0.X): Bug fixes, backward compatible

### Pre-release Versions

Use suffixes for pre-release:

- **Alpha**: `1.1.0-alpha.1`
- **Beta**: `1.1.0-beta.1`
- **Release Candidate**: `1.1.0-rc.1`

### Version Update Process

1. **Update .csproj version:**
   ```xml
   <Version>1.1.0</Version>
   ```

2. **Update release notes:**
   ```xml
   <PackageReleaseNotes>Version 1.1.0: Added new authentication providers, improved error handling</PackageReleaseNotes>
   ```

3. **Create git tag:**
   ```bash
   git tag -a v1.1.0 -m "Release version 1.1.0"
   git push origin v1.1.0
   ```

## Package Validation

### Pre-publish Validation

```bash
# Install validation tool
dotnet tool install -g Microsoft.DotNet.PackageValidation.Cli

# Validate package
dotnet package-validation packages/KDG.MCP.1.0.0.nupkg
```

### Manual Validation Checklist

- [ ] Package builds without errors
- [ ] All dependencies resolved
- [ ] README.md included
- [ ] License file present
- [ ] Symbol package generated (.snupkg)
- [ ] Version number correct
- [ ] Release notes updated
- [ ] No sensitive information included

### Automated Validation

Create GitHub Actions workflow for CI/CD:

```yaml
name: Package Validation
on: [push, pull_request]

jobs:
  validate:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: 8.0.x
      
      - name: Restore dependencies
        run: dotnet restore
      
      - name: Build
        run: dotnet build --no-restore
      
      - name: Pack
        run: dotnet pack --configuration Release --no-build --output ./packages
      
      - name: Validate package
        run: dotnet package-validation packages/KDG.MCP.*.nupkg
```

## Dependencies

### Current Dependencies

The package depends on:

- **ModelContextProtocol** (0.3.0-preview.3) - Core MCP implementation
- **ModelContextProtocol.AspNetCore** (0.3.0-preview.3) - ASP.NET Core integration
- **Microsoft.Extensions.*** - Standard .NET extensions
- **Microsoft.AspNetCore.*** - ASP.NET Core components

### Dependency Management

**Preview Dependencies Warning:**
The package currently depends on preview versions of ModelContextProtocol packages. This causes NuGet warnings in stable releases.

**Resolution Options:**
1. **Wait for stable MCP packages** (recommended for production)
2. **Accept preview dependencies** (current approach)
3. **Fork and stabilize dependencies** (advanced scenarios)

### Updating Dependencies

```bash
# Check for updates
dotnet list package --outdated

# Update specific package
dotnet add package ModelContextProtocol --version <new-version>

# Update all packages (use with caution)
dotnet add package --update-all
```

## Troubleshooting

### Common Package Issues

**Build errors during pack:**
- Check for compilation errors: `dotnet build`
- Verify all dependencies restored: `dotnet restore`
- Clean build artifacts: `dotnet clean`

**Missing metadata:**
- Verify all required properties in .csproj
- Check README.md is included in package
- Ensure LICENSE file exists

**Symbol debugging not working:**
- Verify .snupkg generated alongside .nupkg
- Check symbol package uploaded to NuGet.org
- Enable source link in IDE debugging settings

**Package not found after publishing:**
- Allow time for NuGet.org indexing (up to 15 minutes)
- Clear local NuGet cache: `dotnet nuget locals all --clear`
- Verify package published successfully on NuGet.org website

### Support

For package-related issues:
1. Check GitHub Issues
2. Review NuGet.org package page
3. Contact repository maintainers
