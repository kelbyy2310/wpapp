using System;
using System.Windows;
using Microsoft.Phone.Controls;

namespace FlacPlayerWP81
{
    public partial class App : Application
    {
        public static PhoneApplicationFrame RootFrame { get; private set; }

        public App()
        {
            UnhandledException += Application_UnhandledException;
            InitializeComponent();
            RootFrame = new PhoneApplicationFrame();
            RootVisual = RootFrame;
        }

        private void Application_UnhandledException(object sender, ApplicationUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            MessageBox.Show("Lỗi hệ thống: " + e.ExceptionObject.Message);
        }
    }
}
