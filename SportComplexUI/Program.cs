using System.Windows;
using System;

namespace SportComplexUI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            var app = new App();

            // 1. Ініціалізація компонентів з App.xaml
            // Цей метод згенерований App.xaml.g.cs і завантажує ресурси
            app.InitializeComponent();

            // 2. Запуск додатка та відкриття головного вікна
            // Application.Run() починає цикл повідомлень WPF
            app.Run(new MainWindow());
        }
    }
}