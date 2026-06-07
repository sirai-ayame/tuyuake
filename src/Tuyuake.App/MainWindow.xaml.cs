using System.Numerics;
using System.Text.Json;
using DropDownTerminal.App.Services;
using DropDownTerminal.Contracts.Messages;
using DropDownTerminal.Settings.Models;
using DropDownTerminal.Settings.Profiles;
using DropDownTerminal.Shell.Abstractions;
using DropDownTerminal.Shell.Models;
using DropDownTerminal.TerminalBridge.Abstractions;
using DropDownTerminal.TerminalBridge.Models;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Composition;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.Web.WebView2.Core;
using WinRT.Interop;
using Windows.Graphics;
using DropDownTerminal.Settings;

namespace DropDownTerminal.App;

public sealed partial class MainWindow : Window, IDropDownWindow
{
    private readonly AppSettings _settings;
    private readonly IProfileResolver _profileResolver;
    private readonly ITerminalSessionManager _terminalSessionManager;
    private readonly ILogger<MainWindow> _logger;
    private readonly Dictionary<string, ITerminalSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _animationGate = new(1, 1);

    private AppWindow? _appWindow;
    private Task? _initializationTask;
    private string? _activeSessionId;
    private bool _webViewReady;

    public MainWindow(
        AppSettings settings,
        IProfileResolver profileResolver,
        ITerminalSessionManager terminalSessionManager,
        ILogger<MainWindow> logger)
    {
        _settings = settings;
        _profileResolver = profileResolver;
        _terminalSessionManager = terminalSessionManager;
        _logger = logger;
        InitializeComponent();
    }

    public Task EnsureInitializedAsync()
    {
        _initializationTask ??= InitializeCoreAsync();
        return _initializationTask;
    }

    public void HideImmediately()
    {
        EnsureAppWindow();
        _appWindow?.Hide();
    }

    public async Task ShowAsync(MonitorBounds monitor, double heightRatio, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync().ConfigureAwait(true);
        EnsureAppWindow();

        var height = Math.Max(280, (int)(monitor.Height * heightRatio));
        _appWindow!.MoveAndResize(new RectInt32(monitor.Left, monitor.Top, monitor.Width, height));
        _appWindow.Show();
        Activate();

        await AnimateOffsetAsync(-height, 0, cancellationToken).ConfigureAwait(true);
    }

    public async Task HideAsync(CancellationToken cancellationToken = default)
    {
        EnsureAppWindow();
        var height = Math.Max(1, _appWindow?.Size.Height ?? 1);
        await AnimateOffsetAsync(0, -height, cancellationToken).ConfigureAwait(true);
        _appWindow?.Hide();
    }

    public void ActivateInput()
    {
        Activate();
        TerminalWebView.Focus(FocusState.Programmatic);
    }

    private async Task InitializeCoreAsync()
    {
        try
        {
            EnsureAppWindow();
            RootGrid.Opacity = Math.Clamp(_settings.Appearance.Opacity, 0.2, 1.0);
            StatusText.Text = "Initializing WebView2...";
            UpdateWindowTitle();

            WebView2Bootstrapper.EnsureLoaderAvailable(_logger);
            await TerminalWebView.EnsureCoreWebView2Async();
            _logger.LogInformation(
                "Using WebView2 Runtime {BrowserVersion}.",
                TerminalWebView.CoreWebView2.Environment.BrowserVersionString);
            TerminalWebView.CoreWebView2.Settings.AreDevToolsEnabled = true;
            TerminalWebView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            TerminalWebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            TerminalWebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;

            var assetsDirectory = WebTerminalAssetLocator.Resolve();
            if (Directory.Exists(assetsDirectory))
            {
                TerminalWebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    AppIdentity.WebViewHostName,
                    assetsDirectory,
                    CoreWebView2HostResourceAccessKind.Allow);

                TerminalWebView.Source = new Uri($"https://{AppIdentity.WebViewHostName}/index.html");
                StatusText.Text = "Terminal frontend loaded.";
            }
            else
            {
                TerminalWebView.NavigateToString(
                    """
                    <!doctype html>
                    <html><body style="font-family:Segoe UI;padding:24px;background:#111827;color:#f9fafb">
                    <h2>Web terminal assets are missing</h2>
                    <p>Run <code>npm install</code> and <code>npm run build</code> in <code>src/Tuyuake.WebTerminal</code>.</p>
                    </body></html>
                    """);
                StatusText.Text = "Frontend build not found.";
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "WebView2 initialization failed.");
            TerminalWebView.Visibility = Visibility.Collapsed;
            ErrorOverlay.Visibility = Visibility.Visible;
            ErrorText.Text = $"Web terminal initialization failed.\n{exception.Message}";
            StatusText.Text = "Frontend initialization failed.";
        }
    }

    private async void OnWebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        string? messageType = null;

        try
        {
            using var message = JsonDocument.Parse(args.WebMessageAsJson);
            if (!message.RootElement.TryGetProperty("type", out var typeProperty))
            {
                return;
            }

            messageType = typeProperty.GetString();
            _logger.LogInformation("Received frontend bridge message {MessageType}.", messageType ?? "<unknown>");

            switch (messageType)
            {
                case BridgeMessageTypes.FrontendReady:
                    _webViewReady = true;
                    StatusText.Text = "Frontend connected.";
                    await SendBootstrapStateAsync().ConfigureAwait(true);
                    break;
                case BridgeMessageTypes.CreateSession:
                    var createMessage = JsonSerializer.Deserialize<CreateSessionMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (createMessage is not null)
                    {
                        await CreateSessionAsync(createMessage.ProfileId, createMessage.WorkingDirectory).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.ActivateSession:
                    var activateMessage = JsonSerializer.Deserialize<ActivateSessionMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (activateMessage is not null && _sessions.ContainsKey(activateMessage.SessionId))
                    {
                        _activeSessionId = activateMessage.SessionId;
                        UpdateWindowTitle(_sessions[activateMessage.SessionId].Title);
                        await SendMessageAsync(new SessionActivatedMessage(activateMessage.SessionId)).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.CloseSession:
                    var closeMessage = JsonSerializer.Deserialize<CloseSessionMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (closeMessage is not null)
                    {
                        await CloseSessionAsync(closeMessage.SessionId).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.WriteInput:
                    var inputMessage = JsonSerializer.Deserialize<WriteInputMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (inputMessage is not null && _sessions.TryGetValue(inputMessage.SessionId, out var session))
                    {
                        await session.WriteInputAsync(inputMessage.Data).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.ResizeSession:
                    var resizeMessage = JsonSerializer.Deserialize<ResizeSessionMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (resizeMessage is not null && _sessions.TryGetValue(resizeMessage.SessionId, out var resizeSession))
                    {
                        await resizeSession.ResizeAsync(resizeMessage.Cols, resizeMessage.Rows).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.RequestOpenLink:
                    var requestOpenLinkMessage = JsonSerializer.Deserialize<RequestOpenLinkMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (requestOpenLinkMessage is not null)
                    {
                        await RequestOpenLinkAsync(requestOpenLinkMessage.Url).ConfigureAwait(true);
                    }

                    break;
                case BridgeMessageTypes.OpenLinkConfirmationResult:
                    var linkMessage = JsonSerializer.Deserialize<OpenLinkConfirmationResultMessage>(args.WebMessageAsJson, BridgeJson.SerializerOptions);
                    if (linkMessage is not null && linkMessage.Confirmed)
                    {
                        OpenExternalLink(linkMessage.Url);
                    }

                    break;
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to handle frontend message {MessageType}.", messageType ?? "<unknown>");
            StatusText.Text = "Host bridge error.";
            await SendMessageAsync(new HostErrorMessage("The terminal host could not process a request.", exception.Message)).ConfigureAwait(true);
        }
    }

    private async Task SendBootstrapStateAsync()
    {
        var bootstrap = new BootstrapStateMessage(
            _settings.DefaultProfileId,
            _settings.Profiles.Select(profile => new ProfileDescriptor(profile.Id, profile.DisplayName, profile.DefaultTabTitle, profile.Icon)).ToArray(),
            CreateAppearanceState(),
            CreateKeybindingState(),
            _sessions.Values.Select(session => new SessionDescriptor(session.SessionId, session.ProfileId, session.Title, session.SessionId == _activeSessionId)).ToArray());

        _logger.LogInformation(
            "Sending bootstrap state with default profile {DefaultProfileId} and {ProfileCount} profiles.",
            _settings.DefaultProfileId,
            _settings.Profiles.Count);
        await SendMessageAsync(bootstrap).ConfigureAwait(true);
    }

    private async Task CreateSessionAsync(string profileId, string? workingDirectoryOverride)
    {
        try
        {
            _logger.LogInformation(
                "Creating session for profile {ProfileId} with working directory override {WorkingDirectoryOverride}.",
                profileId,
                workingDirectoryOverride ?? "<none>");
            var resolvedProfile = _profileResolver.Resolve(_settings, profileId, workingDirectoryOverride);
            var sessionId = Guid.NewGuid().ToString("N");
            var session = await _terminalSessionManager.CreateSessionAsync(new TerminalSessionOptions
            {
                SessionId = sessionId,
                ProfileId = resolvedProfile.Id,
                Title = resolvedProfile.DefaultTabTitle,
                Command = resolvedProfile.Command,
                Arguments = resolvedProfile.Arguments,
                WorkingDirectory = resolvedProfile.WorkingDirectory,
                Environment = resolvedProfile.Environment
            }).ConfigureAwait(true);

            session.OutputReceived += OnSessionOutputReceived;
            session.Exited += OnSessionExited;
            _sessions[sessionId] = session;
            _activeSessionId = sessionId;
            UpdateWindowTitle(resolvedProfile.DisplayName);
            StatusText.Text = $"Session started: {resolvedProfile.DisplayName}";

            _logger.LogInformation(
                "Started session {SessionId} for profile {ProfileId} with command {Command}.",
                sessionId,
                resolvedProfile.Id,
                resolvedProfile.Command);

            await SendMessageAsync(new SessionCreatedMessage(sessionId, resolvedProfile.Id, resolvedProfile.DefaultTabTitle, true)).ConfigureAwait(true);
            await SendMessageAsync(new SessionActivatedMessage(sessionId)).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to create session for profile {ProfileId}.", profileId);
            StatusText.Text = $"Failed to start {profileId}.";
            await SendMessageAsync(new HostErrorMessage($"Failed to start profile '{profileId}'.", exception.Message)).ConfigureAwait(true);
        }
    }

    private async Task CloseSessionAsync(string sessionId)
    {
        if (!_sessions.Remove(sessionId))
        {
            return;
        }

        await _terminalSessionManager.CloseSessionAsync(sessionId).ConfigureAwait(true);
        if (_activeSessionId == sessionId)
        {
            _activeSessionId = _sessions.Keys.LastOrDefault();
        }

        UpdateWindowTitle(GetActiveSessionTitle());
        await SendMessageAsync(new SessionClosedMessage(sessionId)).ConfigureAwait(true);

        if (_activeSessionId is not null)
        {
            await SendMessageAsync(new SessionActivatedMessage(_activeSessionId)).ConfigureAwait(true);
        }
    }

    private void OnSessionOutputReceived(object? sender, TerminalOutputEventArgs e)
    {
        if (!_webViewReady || sender is not ITerminalSession session)
        {
            return;
        }

        var sanitizedData = TerminalOutputSanitizer.Sanitize(e.Data, _settings.Security);
        _ = DispatcherQueue.TryEnqueue(async () =>
            await SendMessageAsync(new SessionOutputMessage(session.SessionId, sanitizedData)).ConfigureAwait(true));
    }

    private void OnSessionExited(object? sender, TerminalSessionExitedEventArgs e)
    {
        if (sender is not ITerminalSession session)
        {
            return;
        }

        if (!_sessions.Remove(session.SessionId))
        {
            return;
        }

        if (_activeSessionId == session.SessionId)
        {
            _activeSessionId = _sessions.Keys.LastOrDefault();
        }

        _ = DispatcherQueue.TryEnqueue(async () =>
        {
            StatusText.Text = $"Session exited with code {e.ExitCode}.";
            UpdateWindowTitle(GetActiveSessionTitle());
            await SendMessageAsync(new SessionExitedMessage(session.SessionId, e.ExitCode)).ConfigureAwait(true);
            await SendMessageAsync(new SessionClosedMessage(session.SessionId)).ConfigureAwait(true);

            if (_activeSessionId is not null)
            {
                await SendMessageAsync(new SessionActivatedMessage(_activeSessionId)).ConfigureAwait(true);
            }
        });
    }

    private async Task SendMessageAsync<TMessage>(TMessage message)
    {
        if (!_webViewReady || TerminalWebView.CoreWebView2 is null)
        {
            return;
        }

        var json = JsonSerializer.Serialize(message, BridgeJson.SerializerOptions);
        if (message is not null)
        {
            _logger.LogInformation("Sending host bridge message {MessageType}.", message.GetType().Name);
        }

        await DispatcherQueue.EnqueueAsync(() => TerminalWebView.CoreWebView2.PostWebMessageAsJson(json)).ConfigureAwait(true);
    }

    private void EnsureAppWindow()
    {
        if (_appWindow is not null)
        {
            return;
        }

        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);
        _appWindow.SetPresenter(AppWindowPresenterKind.Overlapped);

        if (_appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsAlwaysOnTop = _settings.Window.AlwaysOnTop;
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }
    }

    private AppearanceState CreateAppearanceState()
        => new(
            _settings.Appearance.Theme,
            _settings.Appearance.FontFamily,
            _settings.Appearance.FontSize,
            _settings.Appearance.Opacity,
            _settings.Appearance.UseWebGlRenderer);

    private KeybindingState CreateKeybindingState()
        => new(
            _settings.Keybindings.NewTab,
            _settings.Keybindings.CloseTab,
            _settings.Keybindings.NextTab,
            _settings.Keybindings.PreviousTab);

    private async Task RequestOpenLinkAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            StatusText.Text = "Rejected invalid external link.";
            await SendMessageAsync(new HostErrorMessage("Rejected an invalid external link.", url)).ConfigureAwait(true);
            return;
        }

        if (_settings.Security.ConfirmExternalLinks)
        {
            await SendMessageAsync(new ConfirmOpenLinkMessage(uri.ToString())).ConfigureAwait(true);
            return;
        }

        OpenExternalLink(uri.ToString());
    }

    private void OpenExternalLink(string url)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    private async Task AnimateOffsetAsync(float from, float to, CancellationToken cancellationToken)
    {
        await _animationGate.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            var visual = ElementCompositionPreview.GetElementVisual(RootGrid);
            visual.Offset = new Vector3(0, from, 0);

            var compositor = visual.Compositor;
            var animation = compositor.CreateScalarKeyFrameAnimation();
            animation.InsertKeyFrame(1f, to);
            animation.Duration = TimeSpan.FromMilliseconds(180);

            var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            batch.Completed += (_, _) => completion.TrySetResult();
            visual.StartAnimation("Offset.Y", animation);
            batch.End();

            await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _animationGate.Release();
        }
    }

    private void UpdateWindowTitle(string? sessionTitle = null)
    {
        // TODO
    }

    private string? GetActiveSessionTitle()
    {
        if (_activeSessionId is null)
        {
            return null;
        }

        return _sessions.TryGetValue(_activeSessionId, out var session)
            ? session.Title
            : null;
    }
}
