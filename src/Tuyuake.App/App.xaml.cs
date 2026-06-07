using DropDownTerminal.App.Logging;
using DropDownTerminal.App.Services;
using DropDownTerminal.Settings;
using DropDownTerminal.Settings.Models;
using DropDownTerminal.Settings.Persistence;
using DropDownTerminal.Settings.Profiles;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Services;
using DropDownTerminal.Shell.Windows;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Native;
using DropDownTerminal.TerminalBridge.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using System.Diagnostics;

namespace DropDownTerminal.App;

public partial class App : Application
{
    private readonly SingleInstanceGuard _singleInstanceGuard = new(AppIdentity.SingleInstanceName);
    private ServiceProvider? _serviceProvider;
    private MainWindow? _mainWindow;
    private IShellController? _shellController;
    private ITrayIconHost? _trayIconHost;
    private ISettingsStore? _settingsStore;
    private AppSettings? _settings;
    private bool _persistSettingsOnLaunch;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (!_singleInstanceGuard.TryAcquire())
        {
            Exit();
            return;
        }

        Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        var services = new ServiceCollection();
        ConfigureServices(services);

        _serviceProvider = services.BuildServiceProvider();
        _mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        _shellController = _serviceProvider.GetRequiredService<IShellController>();
        _trayIconHost = _serviceProvider.GetRequiredService<ITrayIconHost>();

        _mainWindow.Activate();

        _shellController.InitializeAsync().GetAwaiter().GetResult();
        _trayIconHost.Initialize(
            () => _ = _shellController.ToggleAsync(),
            OnExitRequested);

        var startVisible = Debugger.IsAttached || args.Arguments.Contains("--show", StringComparison.OrdinalIgnoreCase);
        if (startVisible)
        {
            _ = _shellController.ToggleAsync();
        }
        else
        {
            _mainWindow.HideImmediately();
        }

        _ = Task.Run(PersistSettingsIfNeededAsync);
        _ = InitializeMainWindowAsync();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        var settingsPathProvider = new SettingsPathProvider();
        var logDirectory = Path.Combine(settingsPathProvider.RootDirectory, "logs");
        Directory.CreateDirectory(logDirectory);

        var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(new JsonFileLoggerProvider(Path.Combine(logDirectory, $"{DateTime.UtcNow:yyyyMMdd}.jsonl")));
        });
        loggerFactory.CreateLogger<App>().LogInformation("App startup.");

        var settingsStore = new JsonSettingsStore(settingsPathProvider, loggerFactory.CreateLogger<JsonSettingsStore>());
        _persistSettingsOnLaunch = !File.Exists(settingsPathProvider.SettingsFilePath);
        var settings = settingsStore.LoadAsync().GetAwaiter().GetResult();
        _settingsStore = settingsStore;
        _settings = settings;

        services.AddSingleton<ILoggerFactory>(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));

        services.AddSingleton(settingsPathProvider);
        services.AddSingleton<ISettingsStore>(settingsStore);
        services.AddSingleton(settings);
        services.AddSingleton<IProfileResolver, ProfileResolver>();
        services.AddSingleton<IHotkeyService, WindowsGlobalHotkeyService>();
        services.AddSingleton<IMonitorSelector, SystemMonitorSelector>();
        services.AddSingleton<ITrayIconHost, WindowsTrayIconHost>();
        services.AddSingleton<IPseudoConsoleFactory, ConPtyPseudoConsoleFactory>();
        services.AddSingleton<ITerminalSessionManager, TerminalSessionManager>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<IShellController>(serviceProvider =>
            new ShellController(
                serviceProvider.GetRequiredService<IHotkeyService>(),
                serviceProvider.GetRequiredService<IMonitorSelector>(),
                serviceProvider.GetRequiredService<MainWindow>(),
                settings.GlobalHotkey,
                settings.Window,
                serviceProvider.GetRequiredService<ILogger<ShellController>>()));
    }

    private void OnExitRequested()
    {
        _trayIconHost?.Dispose();
        _serviceProvider?.Dispose();
        _singleInstanceGuard.Dispose();
        Exit();
    }

    private async Task InitializeMainWindowAsync()
    {
        if (_serviceProvider is null || _mainWindow is null)
        {
            return;
        }

        var logger = _serviceProvider.GetRequiredService<ILogger<App>>();

        try
        {
            await _mainWindow.EnsureInitializedAsync().ConfigureAwait(true);
            logger.LogInformation("Main window initialized.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Main window initialization failed.");
        }
    }

    private async Task PersistSettingsIfNeededAsync()
    {
        if (!_persistSettingsOnLaunch || _settingsStore is null || _settings is null || _serviceProvider is null)
        {
            return;
        }

        var logger = _serviceProvider.GetRequiredService<ILogger<App>>();

        try
        {
            await _settingsStore.SaveAsync(_settings).ConfigureAwait(false);
            logger.LogInformation("Persisted initial settings.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to persist initial settings.");
        }
    }
}
