using System.Text.Json;
using DropDownTerminal.Settings.Defaults;
using DropDownTerminal.Settings.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DropDownTerminal.Settings.Persistence;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly ILogger<JsonSettingsStore> _logger;
    private readonly SettingsPathProvider _pathProvider;

    public JsonSettingsStore(SettingsPathProvider pathProvider, ILogger<JsonSettingsStore>? logger = null)
    {
        _pathProvider = pathProvider;
        _logger = logger ?? NullLogger<JsonSettingsStore>.Instance;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_pathProvider.RootDirectory);

        var settingsFilePath = ResolveSettingsFilePath();
        if (settingsFilePath is null)
        {
            _logger.LogInformation("Settings file was not found. Using in-memory defaults.");
            return AppSettingsFactory.CreateDefault();
        }

        AppSettings? settings;
        await using (var stream = File.OpenRead(settingsFilePath))
        {
            settings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, _serializerOptions, cancellationToken)
                .ConfigureAwait(false);
        }

        if (settings is null)
        {
            _logger.LogWarning("Settings file was empty. Recreating defaults.");
            return AppSettingsFactory.CreateDefault();
        }

        if (settings.SchemaVersion < AppSettings.CurrentSchemaVersion)
        {
            settings = settings with { SchemaVersion = AppSettings.CurrentSchemaVersion };
        }

        return settings;
    }

    private string? ResolveSettingsFilePath()
    {
        if (File.Exists(_pathProvider.SettingsFilePath))
        {
            return _pathProvider.SettingsFilePath;
        }

        var legacySettingsFilePath = _pathProvider.LegacySettingsFilePath;
        if (legacySettingsFilePath is null || !File.Exists(legacySettingsFilePath))
        {
            return null;
        }

        try
        {
            File.Copy(legacySettingsFilePath, _pathProvider.SettingsFilePath, overwrite: false);
            _logger.LogInformation(
                "Migrated settings from {LegacySettingsFilePath} to {SettingsFilePath}.",
                legacySettingsFilePath,
                _pathProvider.SettingsFilePath);
            return _pathProvider.SettingsFilePath;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to copy legacy settings from {LegacySettingsFilePath}. Using the legacy file in place.",
                legacySettingsFilePath);
            return legacySettingsFilePath;
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_pathProvider.RootDirectory);

        var temporaryPath = $"{_pathProvider.SettingsFilePath}.{Guid.NewGuid():N}.tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(
                stream,
                settings with { SchemaVersion = AppSettings.CurrentSchemaVersion },
                _serializerOptions,
                cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporaryPath, _pathProvider.SettingsFilePath, true);
        _logger.LogInformation("Saved settings to {SettingsFilePath}.", _pathProvider.SettingsFilePath);
    }
}
