// ----------------------------------------------------------------------------------
// ARCHIVO: Program.cs (Console)
// DESCRIPCIÓN: PUNTO DE ENTRADA CLIENTE CONSOLA.
// 1. Carga la API Key automáticamente.
// 2. Realiza el Login (Auth) contra el Backend para obtener Token.
// 3. Inicia el bucle de chat interactivo con el usuario.
// ----------------------------------------------------------------------------------
using HockeySticksConsole;
using Newtonsoft.Json.Linq;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("HockeySticks MCP Console Client");
        Console.WriteLine("-------------------------------");

        Console.WriteLine("HockeySticks MCP Console Client");
        Console.WriteLine("-------------------------------");

        // 1. Load API Key
        string apiKey = LoadApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("ERROR: Could not find API Key in appsettings.json.");
            return;
        }
        Console.WriteLine($"[Config] API Key loaded.");

        // 2. Perform Login
        string token = await LoginAsync();
        if (string.IsNullOrEmpty(token))
        {
            Console.WriteLine("Login failed. Exiting.");
            return;
        }
        Console.WriteLine("[Auth] Login successful!");

        // 3. Connect MCP Client
        var client = new McpClient();
        try
        {
            Console.WriteLine("Connecting to MCP Server...");
            await client.ConnectAsync();
            await client.InitializeAsync();
            await client.ListToolsAsync();

            Console.WriteLine("\nReady! Type a query (e.g., 'Find me a Bauer stick') or 'exit'.");

            while (true)
            {
                Console.Write("\n> ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input) || input.ToLower() == "exit") break;

                Console.WriteLine("Thinking...");
                var response = await client.ProcessQueryAsync(input, apiKey);
                Console.WriteLine($"\nAI: {response}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine("Ensure the Backend is running on port 5032.");
        }
    }

    static string LoadApiKey()
    {
        string[] possiblePaths = 
        {
            Path.Combine("..", "..", "..", "HockeySticksBackend", "appsettings.json"),
            Path.Combine("..", "HockeySticksBackend", "appsettings.json"),
            @"d:\PIAV2\HockeySticksBackend\appsettings.json"
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                try 
                {
                    var json = File.ReadAllText(path);
                    var jObject = JObject.Parse(json);
                    var key = jObject["Google"]?["ApiKey"]?.ToString();
                    if (!string.IsNullOrEmpty(key)) return key;
                }
                catch { }
            }
        }
        return "";
    }

    static async Task<string> LoginAsync()
    {
        Console.WriteLine("\n--- LOGIN ---");
        Console.Write("Username: ");
        var username = Console.ReadLine();
        Console.Write("Password: ");
        var password = Console.ReadLine(); // In real app, mask input

        using var http = new HttpClient();
        var loginData = new { Username = username, Password = password };
        var content = new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(loginData), System.Text.Encoding.UTF8, "application/json");
        
        try
        {
            var response = await http.PostAsync("http://localhost:5032/api/auth/login", content);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var obj = JObject.Parse(json);
                return obj["token"]?.ToString() ?? "";
            }
            else
            {
                Console.WriteLine($"Login failed: {response.StatusCode}");
                return "";
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Connection error: {ex.Message}");
            return "";
        }
    }
}
