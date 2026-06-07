namespace DropDownTerminal.Contracts.Messages;

public sealed record ProfileDescriptor(
    string Id,
    string DisplayName,
    string DefaultTabTitle,
    string? Icon);

public sealed record AppearanceState(
    string Theme,
    string FontFamily,
    double FontSize,
    double Opacity,
    bool UseWebGlRenderer);

public sealed record KeybindingState(
    string NewTab,
    string CloseTab,
    string NextTab,
    string PreviousTab);

public sealed record SessionDescriptor(
    string SessionId,
    string ProfileId,
    string Title,
    bool IsActive);

public sealed record FrontendReadyMessage(string Type = BridgeMessageTypes.FrontendReady);

public sealed record CreateSessionMessage(
    string ProfileId,
    string? WorkingDirectory = null,
    string Type = BridgeMessageTypes.CreateSession);

public sealed record ActivateSessionMessage(
    string SessionId,
    string Type = BridgeMessageTypes.ActivateSession);

public sealed record CloseSessionMessage(
    string SessionId,
    string Type = BridgeMessageTypes.CloseSession);

public sealed record WriteInputMessage(
    string SessionId,
    string Data,
    string Type = BridgeMessageTypes.WriteInput);

public sealed record ResizeSessionMessage(
    string SessionId,
    int Cols,
    int Rows,
    string Type = BridgeMessageTypes.ResizeSession);

public sealed record RequestOpenLinkMessage(
    string Url,
    string Type = BridgeMessageTypes.RequestOpenLink);

public sealed record OpenLinkConfirmationResultMessage(
    string Url,
    bool Confirmed,
    string Type = BridgeMessageTypes.OpenLinkConfirmationResult);

public sealed record BootstrapStateMessage(
    string DefaultProfileId,
    IReadOnlyList<ProfileDescriptor> Profiles,
    AppearanceState Appearance,
    KeybindingState Keybindings,
    IReadOnlyList<SessionDescriptor> Sessions,
    string Type = BridgeMessageTypes.BootstrapState);

public sealed record SessionCreatedMessage(
    string SessionId,
    string ProfileId,
    string Title,
    bool IsActive,
    string Type = BridgeMessageTypes.SessionCreated);

public sealed record SessionOutputMessage(
    string SessionId,
    string Data,
    string Type = BridgeMessageTypes.SessionOutput);

public sealed record SessionExitedMessage(
    string SessionId,
    int ExitCode,
    string Type = BridgeMessageTypes.SessionExited);

public sealed record SessionActivatedMessage(
    string SessionId,
    string Type = BridgeMessageTypes.SessionActivated);

public sealed record SessionClosedMessage(
    string SessionId,
    string Type = BridgeMessageTypes.SessionClosed);

public sealed record SettingsUpdatedMessage(
    AppearanceState Appearance,
    KeybindingState Keybindings,
    string Type = BridgeMessageTypes.SettingsUpdated);

public sealed record HostErrorMessage(
    string Message,
    string? Detail = null,
    string Type = BridgeMessageTypes.HostError);

public sealed record ConfirmOpenLinkMessage(
    string Url,
    string Type = BridgeMessageTypes.ConfirmOpenLink);
