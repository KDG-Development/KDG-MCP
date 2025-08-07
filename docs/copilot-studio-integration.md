# Microsoft Copilot Studio Integration Guide

This guide shows how to securely integrate your KDG.MCP API with Microsoft Copilot Studio using OAuth 2.0 authentication.

## Prerequisites
- Azure Active Directory tenant
- Microsoft Copilot Studio access
- MCP authentication configured in your application

## Step 1: Azure AD App Registration

### 1. Create App Registration
1. Go to Azure Portal → Azure Active Directory → App registrations
2. Click "New registration"
3. **Name**: "Copilot Studio MCP Connector"
4. **Account types**: "Accounts in this organizational directory only"
5. **Redirect URI**: Leave blank (using client credentials flow)
6. Click "Register"

### 2. Configure API Exposure
1. Go to "Expose an API" tab
2. **Set Application ID URI**: `api://[your-client-id]`
3. **Add a scope**:
   - Scope name: `access_as_copilot`
   - Admin consent display name: "Access MCP API as Copilot"
   - Admin consent description: "Allows Copilot Studio to access MCP tools"
   - State: Enabled

### 3. Create Client Secret
1. Go to "Certificates & secrets" tab
2. Click "New client secret"
3. **Description**: "Copilot Studio Integration"
4. **Expires**: 24 months (recommended)
5. **Copy the secret value** (you won't see it again!)

### 4. Note These Values
- Application (client) ID
- Directory (tenant) ID
- Client secret value

## Step 2: Copilot Studio Custom Connector

### 1. Create Custom Connector
1. In Copilot Studio, go to **Settings → Custom Connectors**
2. Click "New custom connector"
3. Choose "Create from OpenAPI"
4. **Import from URL**: `https://your-app-domain/api/mcp/openapi.json`

### 2. Configure Security
Fill in the OAuth 2.0 configuration:

| Field | Value |
|-------|-------|
| Authentication type | `OAuth 2.0` |
| Identity Provider | `Generic OAuth 2` |
| Client ID | `[Your Azure AD App Client ID]` |
| Client secret | `[Your Azure AD App Client Secret]` |
| Authorization URL | `https://login.microsoftonline.com/[tenant-id]/oauth2/v2.0/authorize` |
| Token URL | `https://login.microsoftonline.com/[tenant-id]/oauth2/v2.0/token` |
| Refresh URL | `https://login.microsoftonline.com/[tenant-id]/oauth2/v2.0/token` |
| Scope | `api://[your-app-client-id]/.default` |

### 3. Test Connection
1. Save the connector
2. Click "Test" → "New connection"
3. Authorize when prompted
4. Connection should succeed

## Step 3: Use MCP Tools in Copilot

### 1. Create Topic
1. Create new topic in your copilot
2. Add "Call an action" node
3. Select your custom connector
4. Choose an MCP tool action

### 2. Configure Parameters
- Map user inputs to tool parameters
- Configure response handling
- Test the flow

## Example Copilot Flow
```
User: "Show me recent intake records"
↓
Copilot calls: GetIntakeList
Parameters: { page: 1, searchText: "" }
↓
Returns: { data: [...], totalPages: 5 }
↓
Copilot: "Found 25 intake records across 5 pages..."
```

## Security Best Practices

### Token Management
- **Token Scope**: Use `.default` scope for application permissions
- **Secret Rotation**: Regularly rotate client secrets
- **Least Privilege**: Grant only necessary roles to the service account

### Network Security
- **HTTPS Only**: Always use HTTPS in production
- **Public Access**: MCP endpoints must be publicly accessible to Copilot Studio
- **Rate Limiting**: Consider implementing rate limiting for production APIs

### Access Control
- **Role-Based**: Use `[Authorize(Roles="...")]` attributes on MCP tools
- **Audit Logging**: Log all MCP tool executions for security monitoring
- **Token Validation**: Ensure token validator properly checks all claims

## Troubleshooting

### Connection Issues
**Problem**: "Invalid client credentials" error
- **Solution**: Verify client ID and secret are correct
- **Check**: Ensure client secret hasn't expired

**Problem**: "Invalid scope" error  
- **Solution**: Confirm API scope is properly exposed in Azure AD
- **Check**: Verify scope format: `api://[client-id]/.default`

**Problem**: "Unauthorized" responses
- **Solution**: Check user roles and permissions
- **Check**: Ensure `[Authorize]` attributes match user's role claims

### Authentication Issues
**Problem**: Token validation failing
- **Solution**: Verify `IAuthService` is working correctly
- **Check**: Test token validation manually with Postman

**Problem**: Middleware not protecting endpoints
- **Solution**: Ensure `UseMCPAuthentication()` is called in correct order
- **Check**: Verify middleware registration in `Program.cs`

### Testing Tips
1. **Manual Testing**: Use Postman to test OAuth flow manually
2. **OpenAPI Spec**: Verify security schemes appear in `/api/mcp/openapi.json`
3. **Logs**: Check application logs for authentication failures
4. **Network**: Use browser dev tools to inspect HTTP requests/responses

## Support
For additional help:
- Check the main [README.md](../README.md) for basic setup
- Review authentication middleware logs
- Test endpoints using `/api/mcp/swagger`