using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace QuickMicSwitcher;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AppPaths.EnsureAppDataDirectory();
        AppLogger.Info(nameof(App), "Application startup.");
        RegisterUnhandledExceptionLogging();
        StartMenuShortcutManager.EnsureShortcutExists();

        var silentStartupRequested = StartupManager.HasSilentStartupArgument(e.Args);
        var launchSilently = ShouldLaunchSilently(silentStartupRequested);

        var mainWindow = new MainWindow(launchSilently);
        MainWindow = mainWindow;

        base.OnStartup(e);
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLogger.Info(nameof(App), $"Application exit (code: {e.ApplicationExitCode}).");
        base.OnExit(e);
    }

    private void RegisterUnhandledExceptionLogging()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnTaskSchedulerUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLogger.Error(nameof(App), "Unhandled UI exception.", e.Exception);
    }

    private void OnCurrentDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception;
        AppLogger.Error(nameof(App), $"Unhandled non-UI exception (terminating: {e.IsTerminating}).", exception);
    }

    private void OnTaskSchedulerUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        AppLogger.Error(nameof(App), "Unobserved task exception.", e.Exception);
    }

    private static bool ShouldLaunchSilently(bool silentStartupRequested)
    {
        if (!silentStartupRequested)
        {
            return false;
        }

        try
        {
            var settings = new SettingsStore().Load();
            var isEnabled = settings.StartWithWindows && settings.StartSilentlyWithWindows;

            if (!isEnabled)
            {
                AppLogger.Info(nameof(App), "Silent startup argument ignored because the option is disabled.");
            }

            return isEnabled;
        }
        catch (Exception ex)
        {
            AppLogger.Warning(nameof(App), $"Failed to evaluate silent startup settings: {ex.Message}");
            return false;
        }
    }
}
