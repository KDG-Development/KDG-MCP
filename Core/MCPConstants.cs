namespace KDG.MCP.Core;

/// <summary>
/// Constants for Model Context Protocol implementation - ensures no magic strings
/// </summary>
public static class MCPConstants
{
    /// <summary>
    /// MCP Protocol methods
    /// </summary>
    public static class Methods
    {
        public const string ToolsList = "tools/list";
        public const string ToolsCall = "tools/call";
    }
    
    /// <summary>
    /// JSON-RPC 2.0 protocol constants
    /// </summary>
    public static class JsonRpc
    {
        public const string Version = "2.0";
        public const string Result = "result";
        public const string Error = "error";
        public const string Id = "id";
        public const string Method = "method";
        public const string Params = "params";
    }
    
    /// <summary>
    /// Tool call parameter names
    /// </summary>
    public static class ToolCall
    {
        public const string Name = "name";
        public const string Arguments = "arguments";
    }
    

    /// <summary>
    /// JSON-RPC 2.0 error codes
    /// </summary>
    public static class ErrorCodes
    {
        public const int InvalidRequest = -32600;
        public const int MethodNotFound = -32601;
        public const int InvalidParams = -32602;
        public const int InternalError = -32603;
        
        // Custom error codes
        public const int ToolNotFound = -32001;
        public const int ToolExecutionError = -32002;
        public const int AuthenticationRequired = -32003;
        public const int AuthorizationFailed = -32004;
    }
    
    /// <summary>
    /// HTTP headers used in MCP communication
    /// </summary>
    public static class Headers
    {
        public const string Authorization = "Authorization";
        public const string ContentType = "Content-Type";
        public const string UserAgent = "User-Agent";
        public const string CorrelationId = "X-Correlation-ID";
    }
    
    /// <summary>
    /// Content types
    /// </summary>
    public static class ContentTypes
    {
        public const string ApplicationJson = "application/json";
    }
    
    /// <summary>
    /// Tool schema types
    /// </summary>
    public static class SchemaTypes
    {
        public const string Object = "object";
        public const string String = "string";
        public const string Integer = "integer";
        public const string Number = "number";
        public const string Boolean = "boolean";
        public const string Array = "array";
    }
    
    /// <summary>
    /// Tool content types
    /// </summary>
    public static class ContentType
    {
        public const string Text = "text";
        public const string Json = "application/json";
        public const string Html = "text/html";
    }
}