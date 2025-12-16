using Newtonsoft.Json;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace HockeySticksWPF
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            var loginRequest = new { Username = UsernameBox.Text, Password = PasswordBox.Password };
            var content = new StringContent(JsonConvert.SerializeObject(loginRequest), Encoding.UTF8, "application/json");

            try
            {
                var response = await MainWindow.Client.PostAsync("auth/login", content);
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    dynamic? data = JsonConvert.DeserializeObject(responseString);
                    MainWindow.JwtToken = data?.token;
                    MainWindow.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", MainWindow.JwtToken);
                    
                    MessageBox.Show("Login Successful!");
                    ((MainWindow)Application.Current.MainWindow).Navigate(new MasterView());
                }
                else
                {
                    MessageBox.Show("Login Failed.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
        }
    }
}
