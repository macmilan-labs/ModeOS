using System;
using System.Windows;
using ModeOS.Services;

namespace ModeOS
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Catch anything unhandled so the app doesn't just vanish silently.
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                Logger.Log($"FATAL: {args.ExceptionObject}");
            };

            DispatcherUnhandledException += (s, args) =>
            {
                Logger.Log($"UI ERROR: {args.Exception}");
                MessageBox.Show(
                    $"Something went wrong:\n{args.Exception.Message}",
                    "ModeOS - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true; // keep the app alive
            };
        }
    }
}
