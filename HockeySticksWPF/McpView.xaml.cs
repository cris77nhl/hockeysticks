using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HockeySticksWPF
{
    public partial class McpView : UserControl
    {
        private McpClient _mcpClient;
        private string _apiKey = "";

        public McpView()
        {
            InitializeComponent();
            InitializeMcp();
        }

        private async void InitializeMcp()
        {
            try
            {
                // Try to read API Key from Backend appsettings
                // Try multiple paths to find appsettings.json
                string[] possiblePaths = 
                {
                    Path.Combine("..", "..", "..", "HockeySticksBackend", "appsettings.json"), // From bin/Debug/net9.0-windows
                    Path.Combine("..", "HockeySticksBackend", "appsettings.json"),             // From Project Root
                    @"d:\PIAV2\HockeySticksBackend\appsettings.json"                           // Absolute Fallback
                };

                string appSettingsPath = null;
                foreach (var path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        appSettingsPath = path;
                        break;
                    }
                }

                if (appSettingsPath != null)
                {
                    var json = File.ReadAllText(appSettingsPath);
                    var jObject = JObject.Parse(json);
                    _apiKey = jObject["Google"]?["ApiKey"]?.ToString();

                    if (string.IsNullOrEmpty(_apiKey))
                    {
                         ChatHistory.AppendText("System: WARNING - API Key not found in appsettings.json!\n");
                    }
                    else
                    {
                        ChatHistory.AppendText($"System: API Key loaded (Length: {_apiKey.Length})\n");
                    }
                }
                else
                {
                     ChatHistory.AppendText("System: CRITICAL ERROR - Could not find appsettings.json in any expected location.\n");
                }

                _mcpClient = new McpClient();
                ChatHistory.AppendText("System: Connecting to MCP Server...\n");
                await _mcpClient.ConnectAsync();
                await _mcpClient.InitializeAsync();
                await _mcpClient.ListToolsAsync();
                ChatHistory.AppendText("System: Connected and Ready!\n\n");
            }
            catch (Exception ex)
            {
                ChatHistory.AppendText($"System: Error connecting - {ex.Message}\n\n");
            }
        }

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            await SendQuery();
        }

        private async void QueryBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await SendQuery();
            }
        }

        private async Task SendQuery()
        {
            string query = QueryBox.Text;
            if (string.IsNullOrWhiteSpace(query)) return;

            ChatHistory.AppendText($"You: {query}\n");
            QueryBox.Clear();

            try
            {
                if (_mcpClient == null)
                {
                    ChatHistory.AppendText("System: MCP Client not initialized.\n\n");
                    return;
                }

                ChatHistory.AppendText("AI: Thinking...\n");
                var response = await _mcpClient.ProcessQueryAsync(query, _apiKey);
                ChatHistory.AppendText($"AI: {response}\n\n");
                ChatHistory.ScrollToEnd();
            }
            catch (Exception ex)
            {
                ChatHistory.AppendText($"System: Error - {ex.Message}\n\n");
            }
        }
    }
}
