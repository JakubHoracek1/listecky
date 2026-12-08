using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Listecky.Services;
using Listecky.ViewModels;
using Listecky.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Wpf.Ui.Appearance;

namespace Listecky;

public partial class App : Application
{
    private IHost? _host;
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Databázový soubor smí mít otevřený jen jedna instance aplikace.
        _singleInstance = new Mutex(true, "Listecky.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Lístečky už běží.", "Lístečky");
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnUnhandledException;

        // Teplý akcent místo systémové modré, aby ladil se dřevem a korkem.
        ApplicationAccentColorManager.Apply((Color)FindResource("AccentColor"), ApplicationTheme.Light);

        try
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);
            _host = BuildHost();
            _host.Start();
            _host.Services.GetRequiredService<MainWindow>().Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Aplikaci se nepodařilo spustit");
            ShowError("Aplikaci se nepodařilo spustit.", ex);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        Log.CloseAndFlush();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private static IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();

        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(AppPaths.LogFile, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateLogger();
        builder.Services.AddSerilog();

        builder.Services.AddSingleton<INoteRepository>(_ => new LiteDbNoteRepository(AppPaths.Database));
        builder.Services.AddSingleton<BoardViewModel>();
        builder.Services.AddSingleton<MainWindow>();

        return builder.Build();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Neošetřená výjimka");
        ShowError("Došlo k neočekávané chybě.", e.Exception);
        e.Handled = true;
    }

    private static void ShowError(string message, Exception ex) =>
        MessageBox.Show(
            $"{message}\n\n{ex.Message}\n\nPodrobnosti: {AppPaths.DataDirectory}",
            "Lístečky",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
}
