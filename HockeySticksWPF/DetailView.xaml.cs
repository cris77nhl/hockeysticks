using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace HockeySticksWPF
{
    public partial class DetailView : UserControl
    {
        public DetailView()
        {
            InitializeComponent();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(PriceBox.Text, out decimal price) && int.TryParse(FlexBox.Text, out int flex))
            {
                var stick = new
                {
                    Brand = BrandBox.Text,
                    Model = ModelBox.Text,
                    Price = price,
                    Flex = flex,
                    Curve = CurveBox.Text,
                    Hand = HandBox.Text
                };

                var content = new StringContent(JsonConvert.SerializeObject(stick), Encoding.UTF8, "application/json");
                var response = await MainWindow.Client.PostAsync("hockeysticks", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Saved successfully!");
                    ((MainWindow)Application.Current.MainWindow).Navigate(new MasterView());
                }
                else
                {
                    MessageBox.Show("Failed to save.");
                }
            }
            else
            {
                MessageBox.Show("Invalid Price or Flex.");
            }
        }
    }
}
