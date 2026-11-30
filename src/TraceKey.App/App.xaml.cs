using System.Windows;
using TraceKey.App.Services;

namespace TraceKey.App;

public partial class App : System.Windows.Application
{
    private AppCoordinator? _coordinator;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _coordinator = new AppCoordinator();
        _mainWindow = new MainWindow(_coordinator);

        _coordinator.TrayService.ShowMainWindowRequested += () =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                _mainWindow.Show();
                if (_mainWindow.WindowState == WindowState.Minimized)
                    _mainWindow.WindowState = WindowState.Normal;
                _mainWindow.Activate();
            });
        };

        _coordinator.TrayService.ExitRequested += () =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                _mainWindow.AllowRealClose = true;
                _mainWindow.Close();
                _coordinator.Dispose();
                Shutdown();
            });
        };

        bool startMinimized = e.Args.Contains("--minimized", StringComparer.OrdinalIgnoreCase)
                              || _coordinator.Settings.StartMinimized;

        if (!startMinimized)
            _mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _coordinator?.Dispose();
        base.OnExit(e);
    }
}
