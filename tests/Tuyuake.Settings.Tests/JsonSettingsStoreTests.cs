using System.Text.Json;
using DropDownTerminal.Settings.Defaults;
using DropDownTerminal.Settings.Models;
using DropDownTerminal.Settings.Persistence;

namespace DropDownTerminal.Settings.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(Path.GetTempPath(), "tuyuake-tests", Guid.NewGuid().ToString("N"));
    private readonly string _legacyRootDirectory = Path.Combine(Path.GetTempPath(), "yoake-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task LoadAsync_ReturnsDefaultsWhenSettingsFileDoesNotExist()
    {
        var store = CreateStore();

        var settings = await store.LoadAsync();

        Assert.False(File.Exists(Path.Combine(_rootDirectory, "settings.json")));
        Assert.Contains(settings.Profiles, profile => profile.Id == settings.DefaultProfileId);
    }

    [Fact]
    public async Task SaveAsync_AndLoadAsync_RoundTripCustomSettings()
    {
        var store = CreateStore();
        var expected = AppSettingsFactory.CreateDefault() with
        {
            DefaultProfileId = DefaultProfiles.CmdId
        };

        await store.SaveAsync(expected);

        var actual = await store.LoadAsync();

        Assert.Equal(DefaultProfiles.CmdId, actual.DefaultProfileId);
        Assert.Equal(AppSettings.CurrentSchemaVersion, actual.SchemaVersion);
    }

    [Fact]
    public async Task LoadAsync_UpgradesOlderSchemaVersionInMemory()
    {
        Directory.CreateDirectory(_rootDirectory);
        var path = Path.Combine(_rootDirectory, "settings.json");
        var oldSettings = AppSettingsFactory.CreateDefault() with { SchemaVersion = 0 };
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(oldSettings, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));

        var store = CreateStore();
        var migrated = await store.LoadAsync();

        Assert.Equal(AppSettings.CurrentSchemaVersion, migrated.SchemaVersion);
    }

    [Fact]
    public async Task LoadAsync_ImportsLegacySettingsWhenNewPathDoesNotExist()
    {
        Directory.CreateDirectory(_legacyRootDirectory);
        var legacyPath = Path.Combine(_legacyRootDirectory, "settings.json");
        var legacySettings = AppSettingsFactory.CreateDefault() with
        {
            DefaultProfileId = DefaultProfiles.CmdId
        };

        await File.WriteAllTextAsync(
            legacyPath,
            JsonSerializer.Serialize(
                legacySettings,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));

        var store = CreateStore();
        var migrated = await store.LoadAsync();

        Assert.Equal(DefaultProfiles.CmdId, migrated.DefaultProfileId);
        Assert.True(File.Exists(Path.Combine(_rootDirectory, "settings.json")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootDirectory))
        {
            Directory.Delete(_rootDirectory, true);
        }

        if (Directory.Exists(_legacyRootDirectory))
        {
            Directory.Delete(_legacyRootDirectory, true);
        }
    }

    private JsonSettingsStore CreateStore() => new(new SettingsPathProvider(_rootDirectory, _legacyRootDirectory));
}
