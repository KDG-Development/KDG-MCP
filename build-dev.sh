#!/bin/bash

# Generate dynamic timestamp
TIMESTAMP=$(date +%Y%m%d%H%M%S)
VERSION="1.0.0-dev-$TIMESTAMP"

echo "Building development package with version: $VERSION"

# Build the package
dotnet pack --configuration Debug --output ./packages -p:Version=$VERSION

echo "Package created: KDG.MCP.$VERSION.nupkg"
