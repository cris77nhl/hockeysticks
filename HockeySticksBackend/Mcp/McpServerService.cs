// ----------------------------------------------------------------------------------
// ARCHIVO: McpServerService.cs
// DESCRIPCIÓN: EL CEREBRO DEL SERVIDOR MCP.
// 1. Define las "Herramientas" (Tools) que la IA puede usar (filter_sticks, etc.).
// 2. Procesa las peticiones JSON-RPC que llegan desde el cliente.
// 3. Ejecuta la lógica real (consultas a DB) cuando la IA invoca una herramienta.
// ----------------------------------------------------------------------------------
using HockeySticksBackend.Models;
using HockeySticksBackend.Persistence;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace HockeySticksBackend.Mcp
{
    public class McpServerService
    {
        private readonly IHockeyStickRepository _repository;

        public McpServerService(IHockeyStickRepository repository)
        {
            _repository = repository;
        }

        public async Task<JsonRpcResponse> ProcessRequestAsync(JsonRpcRequest request)
        {
            try
            {
                switch (request.Method)
                {
                    case "initialize":
                        return HandleInitialize(request);
                    case "notifications/initialized":
                        return null; // No response needed for notifications
                    case "tools/list":
                        return HandleListTools(request);
                    case "tools/call":
                        return await HandleCallToolAsync(request);
                    case "resources/list":
                        return HandleListResources(request);
                    case "resources/read":
                        return await HandleReadResourceAsync(request);
                    case "prompts/list":
                        return HandleListPrompts(request);
                    case "prompts/get":
                        return await HandleGetPromptAsync(request);
                    default:
                        return new JsonRpcResponse
                        {
                            Id = request.Id,
                            Error = new JsonRpcError { Code = -32601, Message = "Method not found" }
                        };
                }
            }
            catch (Exception ex)
            {
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Error = new JsonRpcError { Code = -32000, Message = ex.Message }
                };
            }
        }

        private JsonRpcResponse HandleInitialize(JsonRpcRequest request)
        {
            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = new InitializeResult
                {
                    ServerInfo = new ImplementationInfo { Name = "HockeySticks-MCP-Server", Version = "1.0.0" },
                    Capabilities = new ServerCapabilities
                    {
                        Tools = new Dictionary<string, object>(),
                        Resources = new Dictionary<string, object>(),
                        Prompts = new Dictionary<string, object>()
                    }
                }
            };
        }

        private JsonRpcResponse HandleListTools(JsonRpcRequest request)
        {
            var tools = new List<McpTool>
            {
                new McpTool
                {
                    Name = "list_sticks",
                    Description = "Get a list of all available hockey sticks",
                    InputSchema = new { type = "object", properties = new { } }
                },
                new McpTool
                {
                    Name = "get_stick_by_brand",
                    Description = "Get hockey sticks filtered by brand",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            brand = new { type = "string", description = "The brand name (e.g., Bauer, CCM)" }
                        },
                        required = new[] { "brand" }
                    }
                },
                new McpTool
                {
                    Name = "filter_sticks",
                    Description = "Filter sticks by detailed criteria (flex, price, kickpoint, category)",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            min_flex = new { type = "integer", description = "Minimum flex" },
                            max_flex = new { type = "integer", description = "Maximum flex" },
                            kickpoint = new { type = "string", description = "Kickpoint (Low, Mid, High, Hybrid)" },
                            category = new { type = "string", description = "Category (Senior, Intermediate, Junior, Youth)" },
                            max_price = new { type = "number", description = "Maximum price" },
                            hand = new { type = "string", description = "Hand (Left, Right)" }
                        }
                    }
                },
                new McpTool
                {
                    Name = "search_sticks",
                    Description = "Search sticks by model name or keyword",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            query = new { type = "string", description = "Search query (e.g., 'Mystery', 'HyperLite')" }
                        },
                        required = new[] { "query" }
                    }
                }
            };

            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = new { tools }
            };
        }

        private async Task<JsonRpcResponse> HandleCallToolAsync(JsonRpcRequest request)
        {
            var paramsObj = request.Params.ToObject<CallToolParams>();
            if (paramsObj == null) throw new ArgumentException("Invalid params");

            if (paramsObj.Name == "list_sticks")
            {
                var sticks = await _repository.GetAllAsync();
                var json = JsonConvert.SerializeObject(sticks);
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new CallToolResult
                    {
                        Content = new List<McpContent> { new McpContent { Text = json } }
                    }
                };
            }
            else if (paramsObj.Name == "get_stick_by_brand")
            {
                string brand = paramsObj.Arguments["brand"]?.ToString() ?? "";
                var allSticks = await _repository.GetAllAsync();
                var filtered = allSticks.Where(s => s.Brand.Contains(brand, StringComparison.OrdinalIgnoreCase)).ToList();
                var json = JsonConvert.SerializeObject(filtered);
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new CallToolResult
                    {
                        Content = new List<McpContent> { new McpContent { Text = json } }
                    }
                };
            }
            else if (paramsObj.Name == "filter_sticks")
            {
                var allSticks = await _repository.GetAllAsync();
                
                // Extract params
                int? minFlex = paramsObj.Arguments.ContainsKey("min_flex") ? int.Parse(paramsObj.Arguments["min_flex"].ToString()) : null;
                int? maxFlex = paramsObj.Arguments.ContainsKey("max_flex") ? int.Parse(paramsObj.Arguments["max_flex"].ToString()) : null;
                decimal? maxPrice = paramsObj.Arguments.ContainsKey("max_price") ? decimal.Parse(paramsObj.Arguments["max_price"].ToString()) : null;
                string kickpoint = paramsObj.Arguments.ContainsKey("kickpoint") ? paramsObj.Arguments["kickpoint"].ToString() : null;
                string category = paramsObj.Arguments.ContainsKey("category") ? paramsObj.Arguments["category"].ToString() : null;
                string hand = paramsObj.Arguments.ContainsKey("hand") ? paramsObj.Arguments["hand"].ToString() : null;

                var filtered = allSticks.Where(s => 
                {
                    if (minFlex.HasValue && s.Flex < minFlex.Value) return false;
                    if (maxFlex.HasValue && s.Flex > maxFlex.Value) return false;
                    if (maxPrice.HasValue && s.Price > maxPrice.Value) return false;
                    if (!string.IsNullOrEmpty(kickpoint) && !s.Kickpoint.Contains(kickpoint, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(category) && !s.Category.Equals(category, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(hand) && !s.Hand.Contains(hand, StringComparison.OrdinalIgnoreCase)) return false;
                    return true;
                }).ToList();

                var json = JsonConvert.SerializeObject(filtered);
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new CallToolResult
                    {
                        Content = new List<McpContent> { new McpContent { Text = json.Length > 2000 ? json.Substring(0, 2000) + "... (truncated)" : json } } 
                    }
                };
            }
            else if (paramsObj.Name == "search_sticks")
            {
                string query = paramsObj.Arguments["query"]?.ToString() ?? "";
                var allSticks = await _repository.GetAllAsync();
                var filtered = allSticks.Where(s => 
                    s.Model.Contains(query, StringComparison.OrdinalIgnoreCase) || 
                    s.Brand.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.Kickpoint.Contains(query, StringComparison.OrdinalIgnoreCase)
                ).ToList();
                var json = JsonConvert.SerializeObject(filtered);
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new CallToolResult
                    {
                        Content = new List<McpContent> { new McpContent { Text = json } }
                    }
                };
            }

            return new JsonRpcResponse
            {
                Id = request.Id,
                Error = new JsonRpcError { Code = -32601, Message = "Tool not found" }
            };
        }

        private JsonRpcResponse HandleListResources(JsonRpcRequest request)
        {
            var resources = new List<McpResource>
            {
                new McpResource
                {
                    Uri = "sticks://all",
                    Name = "All Sticks",
                    Description = "Full inventory of hockey sticks",
                    MimeType = "application/json"
                }
            };

            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = new { resources }
            };
        }

        private async Task<JsonRpcResponse> HandleReadResourceAsync(JsonRpcRequest request)
        {
            var paramsObj = request.Params.ToObject<ReadResourceParams>();
            if (paramsObj?.Uri == "sticks://all")
            {
                var sticks = await _repository.GetAllAsync();
                var json = JsonConvert.SerializeObject(sticks);
                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new ReadResourceResult
                    {
                        Contents = new List<McpResourceContent>
                        {
                            new McpResourceContent { Uri = "sticks://all", MimeType = "application/json", Text = json }
                        }
                    }
                };
            }

            return new JsonRpcResponse
            {
                Id = request.Id,
                Error = new JsonRpcError { Code = -32602, Message = "Resource not found" }
            };
        }

        private JsonRpcResponse HandleListPrompts(JsonRpcRequest request)
        {
            var prompts = new List<McpPrompt>
            {
                new McpPrompt
                {
                    Name = "recommend_stick",
                    Description = "Recommend a stick based on player profile",
                    Arguments = new List<McpPromptArgument>
                    {
                        new McpPromptArgument { Name = "weight_kg", Description = "Player weight in kg", Required = true },
                        new McpPromptArgument { Name = "position", Description = "Player position (Forward/Defense)", Required = false }
                    }
                }
            };

            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = new { prompts }
            };
        }

        private async Task<JsonRpcResponse> HandleGetPromptAsync(JsonRpcRequest request)
        {
            var paramsObj = request.Params.ToObject<GetPromptParams>();
            if (paramsObj?.Name == "recommend_stick")
            {
                string weight = paramsObj.Arguments.ContainsKey("weight_kg") ? paramsObj.Arguments["weight_kg"] : "unknown";
                string position = paramsObj.Arguments.ContainsKey("position") ? paramsObj.Arguments["position"] : "unknown";

                // Heuristic for Flex
                string flexRecommendation = "unknown";
                if (int.TryParse(weight, out int w))
                {
                    flexRecommendation = $"{(int)(w * 2.2 / 2)} (Weight/2 rule)";
                }

                var message = $"User Profile:\n- Weight: {weight}kg\n- Position: {position}\n- Recommended Flex: {flexRecommendation}\n\n" +
                              "Please analyze the available sticks (use the 'list_sticks' tool if needed) and recommend the best match.";

                return new JsonRpcResponse
                {
                    Id = request.Id,
                    Result = new GetPromptResult
                    {
                        Messages = new List<McpMessage>
                        {
                            new McpMessage { Role = "user", Content = message }
                        }
                    }
                };
            }

            return new JsonRpcResponse
            {
                Id = request.Id,
                Error = new JsonRpcError { Code = -32601, Message = "Prompt not found" }
            };
        }
    }
}
