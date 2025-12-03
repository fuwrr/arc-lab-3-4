using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;


namespace SportComplexUI
{
    public partial class ReportWindow : Window
    {
        // Звітний сервіс працює на порту 5002
        private readonly HttpClient httpReport = new() { BaseAddress = new Uri("http://localhost:5002") };
        // MembershipService потрібен, щоб отримати список клієнтів (як у звіті)
        private readonly HttpClient httpMembership = new() { BaseAddress = new Uri("http://localhost:5001") };

        public ReportWindow()
        {
            InitializeComponent();
            this.Loaded += async (s, e) => await LoadCustomers();
        }

        private async Task LoadCustomers()
        {
            try
            {
                // Запит клієнтів у MembershipService (порт 5001)
                var customers = await httpMembership.GetFromJsonAsync<List<Customer>>("api/memberships/customers");
                comboCustomer.ItemsSource = customers;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка завантаження клієнтів: Переконайтесь, що MembershipService (порт 5001) запущений. {ex.Message}");
            }
        }

        private async void ComboCustomer_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboCustomer.SelectedValue is int customerId)
            {
                await ShowReport(customerId);
            }
        }

        private async Task ShowReport(int id)
        {
            txtReport.Text = $"Запит звіту для клієнта ID {id} через ReportingService (порт 5002)...";

            try
            {
                // Синхронний виклик ReportingService (порт 5002)
                var response = await httpReport.GetAsync($"api/reports/customer/{id}/sales");

                var result = response.IsSuccessStatusCode
                    ? await response.Content.ReadFromJsonAsync<object>()
                    : new { error = "Failed to generate report", status = response.StatusCode.ToString() };

                txtReport.Text = FormatJson(result);
            }
            catch (Exception ex)
            {
                txtReport.Text = $"Помилка: Не вдалося підключитися. Перевірте ReportingService (порт 5002) та MembershipService (порт 5001). {ex.Message}";
            }
        }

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