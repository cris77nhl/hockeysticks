using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Controls;

namespace HockeySticksWPF
{
    public partial class MainWindow : Window
    {
        public static HttpClient Client = new HttpClient { BaseAddress = new Uri("http://localhost:5032/api/") };
        public static string? JwtToken;

        public MainWindow()
        {
            InitializeComponent();
            Navigate(new LoginView());
        }

        public void Navigate(System.Windows.Controls.UserControl view)
        {
            MainContent.Content = view;
        }

        private void Login_Click(object sender, RoutedEventArgs e) => Navigate(new LoginView());
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            JwtToken = null;
            Client.DefaultRequestHeaders.Authorization = null;
            Navigate(new LoginView());
        }
        private void Exit_Click(object sender, RoutedEventArgs e) => Close();
        private void Master_Click(object sender, RoutedEventArgs e)
        {
            if (JwtToken == null) MessageBox.Show("Please login first.");
            else Navigate(new MasterView());
        }
        private void Detail_Click(object sender, RoutedEventArgs e)
        {
            if (JwtToken == null) MessageBox.Show("Please login first.");
            else Navigate(new DetailView());
        }
        private void Mcp_Click(object sender, RoutedEventArgs e)
        {
            if (JwtToken == null) MessageBox.Show("Please login first.");
            else Navigate(new McpView());
        }
    }
}