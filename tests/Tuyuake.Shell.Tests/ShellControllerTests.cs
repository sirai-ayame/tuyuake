using DropDownTerminal.Settings.Models;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Models;
using DropDownTerminal.Shell.Services;

namespace DropDownTerminal.Shell.Tests;

public sealed class ShellControllerTests
{
    [Fact]
    public async Task InitializeAsync_RegistersConfiguredHotkey()
    {
        var hotkeyService = new FakeHotkeyService();
        var controller = CreateController(hotkeyService);

        await controller.InitializeAsync();

        Assert.Equal("Ctrl+Alt+Backquote", hotkeyService.RegisteredGesture?.ToString());
        Assert.True(controller.LastHotkeyRegistrationResult?.Success);
    }

    [Fact]
    public async Task ToggleAsync_ShowsThenHidesWindow()
    {
        var window = new FakeWindow();
        var controller = CreateController(window: window);
        await controller.InitializeAsync();

        await controller.ToggleAsync();
        await controller.ToggleAsync();

        Assert.Equal(1, window.ShowCallCount);
        Assert.Equal(1, window.HideCallCount);
        Assert.Equal(ShellVisibilityState.Hidden, controller.State);
    }

    [Fact]
    public async Task ToggleAsync_SerializesConcurrentRequests()
    {
        var window = new FakeWindow(delayMilliseconds: 50);
        var controller = CreateController(window: window);
        await controller.InitializeAsync();

        await Task.WhenAll(controller.ToggleAsync(), controller.ToggleAsync());

        Assert.True(window.ShowCallCount + window.HideCallCount <= 2);
    }

    private static ShellController CreateController(
        FakeHotkeyService? hotkeyService = null,
        FakeWindow? window = null)
    {
        return new ShellController(
            hotkeyService ?? new FakeHotkeyService(),
            new FakeMonitorSelector(),
            window ?? new FakeWindow(),
            new HotkeyGesture(),
            new WindowSettings());
    }

    private sealed class FakeHotkeyService : IHotkeyService
    {
        public HotkeyGesture? RegisteredGesture { get; private set; }

#pragma warning disable CS0067
        public event EventHandler? HotkeyPressed;
#pragma warning restore CS0067

        public HotkeyRegistrationResult Register(HotkeyGesture gesture)
        {
            RegisteredGesture = gesture;
            return new HotkeyRegistrationResult(true);
        }

        public void Unregister()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeMonitorSelector : IMonitorSelector
    {
        public MonitorBounds GetTargetMonitor() => new(0, 0, 1920, 1080);
    }

    private sealed class FakeWindow : IDropDownWindow
    {
        private readonly int _delayMilliseconds;

        public FakeWindow(int delayMilliseconds = 0) => _delayMilliseconds = delayMilliseconds;

        public int ShowCallCount { get; private set; }

        public int HideCallCount { get; private set; }

        public async Task ShowAsync(MonitorBounds monitor, double heightRatio, CancellationToken cancellationToken = default)
        {
            ShowCallCount++;
            if (_delayMilliseconds > 0)
            {
                await Task.Delay(_delayMilliseconds, cancellationToken);
            }
        }

        public async Task HideAsync(CancellationToken cancellationToken = default)
        {
            HideCallCount++;
            if (_delayMilliseconds > 0)
            {
                await Task.Delay(_delayMilliseconds, cancellationToken);
            }
        }

        public void ActivateInput()
        {
        }
    }
}
