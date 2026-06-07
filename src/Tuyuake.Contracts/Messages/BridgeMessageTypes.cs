namespace DropDownTerminal.Contracts.Messages;

public static class BridgeMessageTypes
{
    public const string FrontendReady = "frontendReady";
    public const string CreateSession = "createSession";
    public const string ActivateSession = "activateSession";
    public const string CloseSession = "closeSession";
    public const string WriteInput = "writeInput";
    public const string ResizeSession = "resizeSession";
    public const string RequestOpenLink = "requestOpenLink";
    public const string OpenLinkConfirmationResult = "openLinkConfirmationResult";

    public const string BootstrapState = "bootstrapState";
    public const string SessionCreated = "sessionCreated";
    public const string SessionOutput = "sessionOutput";
    public const string SessionExited = "sessionExited";
    public const string SessionActivated = "sessionActivated";
    public const string SessionClosed = "sessionClosed";
    public const string SettingsUpdated = "settingsUpdated";
    public const string HostError = "hostError";
    public const string ConfirmOpenLink = "confirmOpenLink";
}
