using DropDownTerminal.Settings.Models;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DropDownTerminal.Shell.Services;

public sealed class ShellController : IShellController
{
    private readonly SemaphoreSlim _toggleGate = new(1, 1);
    private readonly IHotkeyService _hotkeyService;
    private readonly IMonitorSelector _monitorSelector;
    private readonly IDropDownWindow _window;
    private readonly HotkeyGesture _gesture;
    private readonly WindowSettings _windowSettings;
    private readonly ILogger<ShellController> _logger;

    public ShellController(
        IHotkeyService hotkeyService,
        IMonitorSelector monitorSelector,
        IDropDownWindow window,
        HotkeyGesture gesture,
        WindowSettings windowSettings,
        ILogger<ShellController>? logger = null)
    {
        _hotkeyService = hotkeyService;
        _monitorSelector = monitorSelector;
        _window = window;
        _gesture = gesture;
        _windowSettings = windowSettings;
        _logger = logger ?? NullLogger<ShellController>.Instance;
        State = ShellVisibilityState.Hidden;
    }

    public ShellVisibilityState State { get; private set; }

    public HotkeyRegistrationResult? LastHotkeyRegistrationResult { get; private set; }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        LastHotkeyRegistrationResult = _hotkeyService.Register(_gesture);
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;

        if (LastHotkeyRegistrationResult.Success)
        {
            _logger.LogInformation("Registered global hotkey {Gesture}.", _gesture);
        }
        else
        {
            _logger.LogWarning("Failed to register global hotkey {Gesture}: {Reason}", _gesture, LastHotkeyRegistrationResult.ErrorMessage);
        }

        return Task.CompletedTask;
    }

    public async Task ToggleAsync(CancellationToken cancellationToken = default)
    {
        await _toggleGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            switch (State)
            {
                case ShellVisibilityState.Hidden:
                    State = ShellVisibilityState.Showing;
                    var monitor = _monitorSelector.GetTargetMonitor();
                    await _window.ShowAsync(monitor, _windowSettings.HeightRatio, cancellationToken).ConfigureAwait(false);
                    _window.ActivateInput();
                    State = ShellVisibilityState.Visible;
                    break;
                case ShellVisibilityState.Visible:
                    State = ShellVisibilityState.Hiding;
                    await _window.HideAsync(cancellationToken).ConfigureAwait(false);
                    State = ShellVisibilityState.Hidden;
                    break;
            }
        }
        finally
        {
            _toggleGate.Release();
        }
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        _ = ToggleAsync();
    }
}
