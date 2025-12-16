namespace HockeySticksBackend.Models
{
    public class McpRequest
    {
        public string Query { get; set; } = string.Empty;
    }

    public class McpResponse
    {
        public string Answer { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty; // "Manual" or "LLM"
    }
}
