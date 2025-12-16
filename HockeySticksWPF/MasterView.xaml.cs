using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

namespace HockeySticksWPF
{
    public partial class MasterView : UserControl
    {
        public MasterView()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                var response = await MainWindow.Client.GetAsync("hockeysticks");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var sticks = JsonConvert.DeserializeObject<List<dynamic>>(content);
                    SticksGrid.ItemsSource = sticks;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading data: {ex.Message}");
            }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadData();
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (SticksGrid.SelectedItem != null)
            {
                dynamic selectedStick = SticksGrid.SelectedItem;
                int id = (int)selectedStick.id;
                var result = MessageBox.Show($"Are you sure you want to delete stick ID {id}?", "Confirm Delete", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    var response = await MainWindow.Client.DeleteAsync($"hockeysticks/{id}");
                    if (response.IsSuccessStatusCode)
                    {
                        await LoadData();
                    }
                    else
                    {
                        MessageBox.Show("Failed to delete.");
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select an item to delete.");
            }
        }
    }
}
