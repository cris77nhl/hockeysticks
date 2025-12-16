// ----------------------------------------------------------------------------------
// ARCHIVO: McpClient.cs (Console)
// DESCRIPCIÓN: ORQUESTADOR DEL CLIENTE (Versión Consola).
// Misma lógica que WPF: Conecta Usuario <-> Gemini <-> Servidor MCP.
// Incluye el System Prompt que define la personalidad y capacidades de la IA.
// ----------------------------------------------------------------------------------
using HockeySticksConsole.Mcp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.WebSockets;
using System.Text;

namespace HockeySticksConsole
{
    public class McpClient
    {
        private ClientWebSocket _webSocket;
        private readonly string _serverUrl = "ws://localhost:5032/mcp";
        private int _msgId = 0;
        private Dictionary<string, TaskCompletionSource<JsonRpcResponse>> _pendingRequests = new();
        private List<McpTool> _availableTools = new();

        public async Task ConnectAsync()
        {
            _webSocket = new ClientWebSocket();
            await _webSocket.ConnectAsync(new Uri(_serverUrl), CancellationToken.None);
            Console.WriteLine("[MCP Client] Connected to WebSocket.");

            // Start listening loop
            _ = Task.Run(ReceiveLoopAsync);
        }

        public async Task InitializeAsync()
        {
            var request = new JsonRpcRequest
            {
                Method = "initialize",
                Params = JToken.FromObject(new InitializeParams
                {
                    ProtocolVersion = "2024-11-05",
                    ClientInfo = new ImplementationInfo { Name = "HockeySticksConsole", Version = "1.0.0" },
                    Capabilities = new ClientCapabilities()
                }),
                Id = _msgId++
            };

            var response = await SendRequestAsync(request);
            Console.WriteLine($"[MCP Client] Initialized. Server: {response.Result}");
        }

        public async Task ListToolsAsync()
        {
            var request = new JsonRpcRequest
            {
                Method = "tools/list",
                Id = _msgId++
            };

            var response = await SendRequestAsync(request);
            var result = JObject.FromObject(response.Result);
            _availableTools = result["tools"].ToObject<List<McpTool>>();
            Console.WriteLine($"[MCP Client] Discovered {_availableTools.Count} tools.");
        }

        public async Task<string> ProcessQueryAsync(string query, string apiKey)
        {
            // 1. Construct System Prompt with Tools
            var toolsJson = JsonConvert.SerializeObject(_availableTools);
            var systemPrompt = "You are an expert Hockey Stick Consultant. You have access to the following tools:\n" +
                               toolsJson + "\n\n" +
                               "IMPORTANT INSTRUCTIONS:\n" +
                               "1. If user asks about a specific stick (e.g., 'Mystery Stick'), use 'search_sticks'.\n" +
                               "2. If user asks for recommendations (e.g., 'I weigh 70kg, shoot slap shots'), you MUST:\n" +
                               "   a. Calculate implied Flex (usually Weight in kg * 2.2 / 2, approx). Example: 70kg -> ~77 Flex.\n" +
                               "   b. Infer Kickpoint from shot style: Slap/One-Timer -> Mid/High. Snap/Wrist -> Low.\n" +
                               "   c. Call 'filter_sticks' with these parameters.\n" +
                               "3. To use a tool, respond ONLY with JSON: { \"tool\": \"...\", \"arguments\": { ... } }\n" +
                               "4. If you don't need a tool, just answer.\n" +
                               "5. ALWAYS answer in Spanish.";

            // 2. Call Gemini (First Pass)
            var messages = new List<dynamic>
            {
                new { role = "user", parts = new[] { new { text = systemPrompt + "\n\nUser: " + query } } }
            };

            var responseText = await CallGeminiAsync(messages, apiKey);

            // 3. Check for Tool Call
            try
            {
                // Clean markdown code blocks if present
                var cleanResponse = responseText.Replace("```json", "").Replace("```", "").Trim();

                // Simple heuristic to detect JSON tool call
                if (cleanResponse.StartsWith("{") && cleanResponse.Contains("\"tool\""))
                {
                    var toolCall = JsonConvert.DeserializeObject<dynamic>(cleanResponse);
                    string toolName = toolCall.tool;
                    var args = toolCall.arguments.ToObject<Dictionary<string, object>>();

                    Console.WriteLine($"[MCP Client] LLM requested tool: {toolName}");

                    // 4. Call MCP Server
                    var mcpResult = await CallMcpToolAsync(toolName, args);

                    // 5. Call Gemini (Second Pass) with Result
                    messages.Add(new { role = "model", parts = new[] { new { text = responseText } } });
                    messages.Add(new { role = "user", parts = new[] { new { text = "Tool Result: " + mcpResult } } });

                    return await CallGeminiAsync(messages, apiKey);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MCP Client] Error parsing tool call: {ex.Message}");
            }

            return responseText;
        }

        private async Task<string> CallMcpToolAsync(string name, Dictionary<string, object> args)
        {
            var request = new JsonRpcRequest
            {
                Method = "tools/call",
                Params = JToken.FromObject(new CallToolParams { Name = name, Arguments = args }),
                Id = _msgId++
            };

            var response = await SendRequestAsync(request);
            var result = JObject.FromObject(response.Result);
            var content = result["content"]?.ToObject<List<McpContent>>();
            return content?.FirstOrDefault()?.Text ?? "No content";
        }

        private async Task<string> CallGeminiAsync(List<dynamic> messages, string apiKey)
        {
            using var httpClient = new HttpClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            var requestBody = new
            {
                contents = messages
            };

            var contentString = JsonConvert.SerializeObject(requestBody);
            
            int maxRetries = 3;
            int delay = 2000;

            for (int i = 0; i < maxRetries; i++)
            {
                var content = new StringContent(contentString, Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(url, content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    dynamic json = JsonConvert.DeserializeObject(responseString);
                    return json?.candidates?[0]?.content?.parts?[0]?.text ?? "Error calling Gemini";
                }
                else if ((int)response.StatusCode == 429)
                {
                    Console.WriteLine($"[Gemini] Rate Limited (429). Retrying in {delay}ms...");
                    await Task.Delay(delay);
                    delay *= 2;
                    continue;
                }
                else
                {
                    Console.WriteLine($"[Gemini Error] Status: {response.StatusCode}");
                    Console.WriteLine($"[Gemini Error] Body: {responseString}");
                    return "Error calling Gemini";
                }
            }

            return "Gemini unavailable (Rate Limited)";
        }

        private async Task<JsonRpcResponse> SendRequestAsync(JsonRpcRequest request)
        {
            var tcs = new TaskCompletionSource<JsonRpcResponse>();
            _pendingRequests[request.Id.ToString()] = tcs;

            var json = JsonConvert.SerializeObject(request);
            var bytes = Encoding.UTF8.GetBytes(json);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

            return await tcs.Task;
        }

        private async Task ReceiveLoopAsync()
        {
            var buffer = new byte[1024 * 4];
            while (_webSocket.State == WebSocketState.Open)
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var response = JsonConvert.DeserializeObject<JsonRpcResponse>(json);

                    if (response?.Id != null && _pendingRequests.TryGetValue(response.Id.ToString(), out var tcs))
                    {
                        tcs.SetResult(response);
                        _pendingRequests.Remove(response.Id.ToString());
                    }
                }
            }
        }
    }
}
