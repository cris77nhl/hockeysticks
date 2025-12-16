using Newtonsoft.Json;
// ----------------------------------------------------------------------------------
// ARCHIVO: McpWebSocketMiddleware.cs
// DESCRIPCIÓN: EL "PORTERO" DEL SERVIDOR.
// Intercepta las conexiones HTTP hacia "/mcp". Si es una petición WebSocket,
// acepta la conexión y mantiene el canal abierto para la comunicación continua
// requerida por el protocolo MCP.
// ----------------------------------------------------------------------------------
using System.Net.WebSockets;
using System.Text;

namespace HockeySticksBackend.Mcp
{
    public class McpWebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceScopeFactory _scopeFactory;

        public McpWebSocketMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory)
        {
            _next = next;
            _scopeFactory = scopeFactory;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path == "/mcp" && context.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                await HandleWebSocketAsync(webSocket);
            }
            else
            {
                await _next(context);
            }
        }

        private async Task HandleWebSocketAsync(WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];
            
            // Create a scope to resolve scoped services (like McpServerService and Repository)
            using var scope = _scopeFactory.CreateScope();
            var mcpService = scope.ServiceProvider.GetRequiredService<McpServerService>();

            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var requestJson = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    Console.WriteLine($"[MCP Server] Received: {requestJson}");

                    try
                    {
                        var request = JsonConvert.DeserializeObject<JsonRpcRequest>(requestJson);
                        if (request != null)
                        {
                            var response = await mcpService.ProcessRequestAsync(request);
                            
                            if (response != null) // Notifications don't have responses
                            {
                                var responseJson = JsonConvert.SerializeObject(response);
                                var responseBytes = Encoding.UTF8.GetBytes(responseJson);
                                await webSocket.SendAsync(new ArraySegment<byte>(responseBytes), WebSocketMessageType.Text, true, CancellationToken.None);
                                Console.WriteLine($"[MCP Server] Sent: {responseJson}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[MCP Server] Error: {ex.Message}");
                    }
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                }
            }
        }
    }
}
