using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Linq;


namespace SportComplexUI
{
    public partial class PurchaseWindow : Window
    {
        private readonly HttpClient http = new() { BaseAddress = new Uri("http://localhost:5001") };

        public PurchaseWindow()
        {
            InitializeComponent();
            this.Loaded += async (s, e) => await LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                // Запит до MembershipService (порт 5001)
                var customers = await http.GetFromJsonAsync<List<Customer>>("api/memberships/customers");
                comboCustomer.ItemsSource = customers;
                if (customers?.Any() == true)
                {
                    // Вибираємо першого клієнта за замовчуванням
                    comboCustomer.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка завантаження клієнтів: Переконайтесь, що MembershipService (порт 5001) запущений. {ex.Message}");
            }
        }

        private async void PurchaseSync_Click(object sender, RoutedEventArgs e)
        {
            await PurchaseMembership("sync");
        }

        private async void PurchaseAsync_Click(object sender, RoutedEventArgs e)
        {
            await PurchaseMembership("async");
        }

        private async Task PurchaseMembership(string approach)
        {
            if (comboCustomer.SelectedValue is not int customerId ||
                string.IsNullOrWhiteSpace(txtType.Text) ||
                !decimal.TryParse(txtPrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Будь ласка, перевірте дані!");
                return;
            }

            var request = new
            {
                customerId,
                membershipType = txtType.Text,
                price
            };

            txtResponse.Text = $"Відправка запиту ({approach})...";

            try
            {
                // Виклик MembershipService (api/memberships/sync або api/memberships/async)
                var response = await http.PostAsJsonAsync($"api/memberships/{approach}", request);
                var result = await response.Content.ReadFromJsonAsync<object>();

                txtResponse.Text = FormatJson(result);

                // Додаткове сповіщення про результат
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"{approach.ToUpper()} успішно завершено!", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Це станеться у SYNC підході, якщо NotificationAPI впаде
                    MessageBox.Show($"Помилка: {response.StatusCode}. Дивись лог.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                txtResponse.Text = $"Помилка: Не вдалося підключитися. Перевірте MembershipService (порт 5001) та NotificationAPI (порт 5003). {ex.Message}";
            }
        }

        // Метод для форматування JSON (аналогічно звіту)
        private string FormatJson(object? obj)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            return JsonSerializer.Serialize(obj, options);
        }
    }
}