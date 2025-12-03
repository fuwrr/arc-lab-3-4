using System.Windows;

namespace SportComplexUI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void OpenPurchaseForm_Click(object sender, RoutedEventArgs e)
        {
            var purchaseWindow = new PurchaseWindow();
            purchaseWindow.ShowDialog();
        }

        private void OpenReportForm_Click(object sender, RoutedEventArgs e)
        {
            var reportWindow = new ReportWindow();
            reportWindow.ShowDialog();
        }
    }
}