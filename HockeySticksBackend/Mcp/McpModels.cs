using Newtonsoft.Json;
using System.Collections.Generic;

namespace HockeySticksBackend.Mcp
{
    // --- Initialize ---
    public class InitializeParams
    {
        [JsonProperty("protocolVersion")]
        public string ProtocolVersion { get; set; }
        [JsonProperty("clientInfo")]
        public ImplementationInfo ClientInfo { get; set; }
        [JsonProperty("capabilities")]
        public ClientCapabilities Capabilities { get; set; }
    }

    public class InitializeResult
    {
        [JsonProperty("protocolVersion")]
        public string ProtocolVersion { get; set; } = "2024-11-05";
        [JsonProperty("serverInfo")]
        public ImplementationInfo ServerInfo { get; set; }
        [JsonProperty("capabilities")]
        public ServerCapabilities Capabilities { get; set; }
    }

    public class ImplementationInfo
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("version")]
        public string Version { get; set; }
    }

    public class ClientCapabilities { }

    public class ServerCapabilities
    {
        [JsonProperty("tools")]
        public Dictionary<string, object> Tools { get; set; }
        [JsonProperty("resources")]
        public Dictionary<string, object> Resources { get; set; }
        [JsonProperty("prompts")]
        public Dictionary<string, object> Prompts { get; set; }
    }

    // --- Tools ---
    public class McpTool
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("inputSchema")]
        public object InputSchema { get; set; }
    }

    public class CallToolParams
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("arguments")]
        public Dictionary<string, object> Arguments { get; set; }
    }

    public class CallToolResult
    {
        [JsonProperty("content")]
        public List<McpContent> Content { get; set; }
        [JsonProperty("isError")]
        public bool IsError { get; set; }
    }

    // --- Resources ---
    public class McpResource
    {
        [JsonProperty("uri")]
        public string Uri { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("mimeType")]
        public string MimeType { get; set; }
    }

    public class ReadResourceParams
    {
        [JsonProperty("uri")]
        public string Uri { get; set; }
    }

    public class ReadResourceResult
    {
        [JsonProperty("contents")]
        public List<McpResourceContent> Contents { get; set; }
    }

    public class McpResourceContent
    {
        [JsonProperty("uri")]
        public string Uri { get; set; }
        [JsonProperty("mimeType")]
        public string MimeType { get; set; }
        [JsonProperty("text")]
        public string Text { get; set; }
    }

    // --- Prompts ---
    public class McpPrompt
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("arguments")]
        public List<McpPromptArgument> Arguments { get; set; }
    }

    public class McpPromptArgument
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("required")]
        public bool Required { get; set; }
    }

    public class GetPromptParams
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("arguments")]
        public Dictionary<string, string> Arguments { get; set; }
    }

    public class GetPromptResult
    {
        [JsonProperty("messages")]
        public List<McpMessage> Messages { get; set; }
    }

    public class McpMessage
    {
        [JsonProperty("role")]
        public string Role { get; set; }
        [JsonProperty("content")]
        public object Content { get; set; } // Can be string or list of content objects
    }

    // --- Shared ---
    public class McpContent
    {
        [JsonProperty("type")]
        public string Type { get; set; } = "text";
        [JsonProperty("text")]
        public string Text { get; set; }
    }
}
