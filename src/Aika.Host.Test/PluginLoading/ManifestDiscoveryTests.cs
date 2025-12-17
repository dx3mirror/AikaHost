using Aika.Host.Core.Enums;
using Aika.Host.Core.PluginLoading;
using System.Text.Json;

namespace Aika.Host.Test.PluginLoading;

[TestFixture]
public class ManifestDiscoveryTests
{
    private string _testPluginDirectory;
    private ManifestDiscovery _manifestDiscovery;

    [SetUp]
    public void SetUp()
    {
        _testPluginDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testPluginDirectory);
        _manifestDiscovery = new ManifestDiscovery();
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_testPluginDirectory))
        {
            Directory.Delete(_testPluginDirectory, recursive: true);
        }
    }

    [Test]
    public void LoadPluginManifestsAsync_ThrowsException_WhenDirectoryNotExists()
    {
        // Arrange
        var nonExistentPath = Path.Combine(_testPluginDirectory, "non-existent");

        // Act & Assert
        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _manifestDiscovery.LoadPluginManifestsAsync(nonExistentPath, CancellationToken.None)
        );

        Assert.That(ex.Message, Does.Contain("Failed to find plugin directory by path"));
        Assert.That(ex.Message, Does.Contain(nonExistentPath));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_ReturnsEmptyList_WhenNoManifestsFound()
    {
        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsSingleManifest_Successfully()
    {
        // Arrange
        await CreatePluginManifestAsync("plugin1", new
        {
            Id = "test.plugin",
            Version = "1.0.0",
            Name = "Test Plugin",
            Description = "Test Description",
            Author = "Test Author",
            License = "MIT"
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo("test.plugin"));
            Assert.That(result[0].Version.ToString(), Is.EqualTo("1.0.0"));
            Assert.That(result[0].Name, Is.EqualTo("Test Plugin"));
            Assert.That(result[0].Description, Is.EqualTo("Test Description"));
            Assert.That(result[0].Author, Is.EqualTo("Test Author"));
            Assert.That(result[0].License, Is.EqualTo("MIT"));
            Assert.That(result[0].PluginLoadType, Is.EqualTo(PluginLoadType.InProcess));
            Assert.That(result[0].PathToPluginFolder, Does.EndWith("plugin1"));
        });
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsOutOfProcessPluginManifest_Successfully()
    {
        // Arrange
        await CreatePluginManifestAsync("plugin1", new
        {
            Id = "test.plugin",
            Version = "1.0.0",
            Name = "Test Plugin",
            Description = "Test Description",
            Author = "Test Author",
            License = "MIT",
            Runtime = new
            {
                Executable = "python",
                Entrypoint = "main.py"
            }
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Runtime, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Runtime.Executable, Is.EqualTo("python"));
            Assert.That(result[0].Runtime.Entrypoint, Is.EqualTo("main.py"));
        });
        Assert.That(result[0].PluginLoadType, Is.EqualTo(PluginLoadType.OutOfProcess));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsMultipleManifests_FromDifferentDirectories()
    {
        // Arrange
        await CreatePluginManifestAsync("plugin1", new
        {
            Id = "plugin.one",
            Version = "1.0.0",
            Name = "Plugin One"
        });

        await CreatePluginManifestAsync("plugin2", new
        {
            Id = "plugin.two",
            Version = "2.0.0",
            Name = "Plugin Two"
        });

        await CreatePluginManifestAsync("subfolder/plugin3", new
        {
            Id = "plugin.three",
            Version = "3.0.0",
            Name = "Plugin Three"
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(3));
        Assert.That(result.Select(m => m.Id), Does.Contain("plugin.one"));
        Assert.That(result.Select(m => m.Id), Does.Contain("plugin.two"));
        Assert.That(result.Select(m => m.Id), Does.Contain("plugin.three"));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsManifestWithRuntime_Successfully()
    {
        // Arrange
        await CreatePluginManifestAsync("plugin-with-runtime", new
        {
            Id = "runtime.plugin",
            Version = "1.5.0",
            Name = "Runtime Plugin",
            Runtime = new
            {
                Executable = "dotnet",
                Args = "Plugin.dll"
            }
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Runtime, Is.Not.Null);
        Assert.That(result[0].Runtime!.Executable, Is.EqualTo("dotnet"));
        Assert.That(result[0].Runtime.Args, Is.EqualTo("Plugin.dll"));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsManifestWithConfiguration_Successfully()
    {
        // Arrange
        await CreatePluginManifestAsync("plugin-with-config", new
        {
            Id = "config.plugin",
            Version = "2.0.0",
            Name = "Config Plugin",
            PluginConfiguration = new
            {
                ApiKey = "test-key-123",
                Timeout = 5000,
                EnableFeature = true
            }
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));

        var config = result[0].GetConfiguration<TestPluginConfiguration>();
        Assert.That(config.ApiKey, Is.EqualTo("test-key-123"));
        Assert.That(config.Timeout, Is.EqualTo(5000));
        Assert.That(config.EnableFeature, Is.True);
    }

    [Test]
    public async Task LoadPluginManifestsAsync_LoadsManifestWithCapabilitiesAndDependencies()
    {
        // Arrange
        await CreatePluginManifestAsync("complex-plugin", new
        {
            Id = "complex.plugin",
            Version = "1.0.0",
            Name = "Complex Plugin",
            Capabilities = new[] { "chat", "file-processing", "notifications" },
            Dependencies = new[]
            {
                new { PluginId = "dep.plugin.one", Version = "1.0.0" },
                new { PluginId = "dep.plugin.two", Version = "2.5.0" }
            }
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Capabilities, Has.Length.EqualTo(3));
        Assert.That(result[0].Capabilities, Does.Contain("chat"));
        Assert.That(result[0].Capabilities, Does.Contain("file-processing"));
        Assert.That(result[0].Dependencies, Has.Length.EqualTo(2));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_ThrowsException_WhenManifestIsInvalidJson()
    {
        // Arrange
        await CreatePluginManifestAsync("invalid-plugin", "{ invalid json content }", isRawJson: true);

        // Act & Assert
        Assert.ThrowsAsync<JsonException>(
            async () => await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None)
        );
    }

    [Test]
    public async Task LoadPluginManifestsAsync_ThrowsException_WhenManifestDeserializesToNull()
    {
        // Arrange
        await CreatePluginManifestAsync("null-plugin", "null", isRawJson: true);

        // Act & Assert
        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None)
        );

        Assert.That(ex.Message, Does.Contain("Failed to parse plugin manifest from file"));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_SetsFullId_Correctly()
    {
        // Arrange
        await CreatePluginManifestAsync("fullid-plugin", new
        {
            Id = "my.plugin",
            Version = "3.2.1",
            Name = "Full ID Test"
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result[0].FullId, Is.EqualTo("my.plugin@3.2.1"));
    }

    [Test]
    public async Task LoadPluginManifestsAsync_HandlesRequiredHostVersion()
    {
        // Arrange
        await CreatePluginManifestAsync("version-plugin", new
        {
            Id = "version.plugin",
            Version = "1.0.0",
            Name = "Version Plugin",
            RequiredHostVersion = "[1.0.0, 2.0.0)"
        });

        // Act
        var result = await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, CancellationToken.None);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].RequiredHostVersion, Is.Not.Null);
    }

    [Test]
    public async Task LoadPluginManifestsAsync_CancellationToken_CancelsOperation()
    {
        // Arrange
        await CreatePluginManifestAsync("cancel-plugin", new
        {
            Id = "cancel.plugin",
            Version = "1.0.0",
            Name = "Cancel Test"
        });

        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            async () => await _manifestDiscovery.LoadPluginManifestsAsync(_testPluginDirectory, cts.Token)
        );
    }

    private async Task<string> CreatePluginManifestAsync(string pluginSubPath, object manifestData, bool isRawJson = false)
    {
        var pluginDir = Path.Combine(_testPluginDirectory, pluginSubPath);
        Directory.CreateDirectory(pluginDir);

        var manifestPath = Path.Combine(pluginDir, "plugin.json");
        var content = isRawJson
            ? manifestData.ToString()!
            : JsonSerializer.Serialize(manifestData, new JsonSerializerOptions { WriteIndented = true });

        await File.WriteAllTextAsync(manifestPath, content);
        return pluginDir;
    }

    private class TestPluginConfiguration
    {
        public string ApiKey { get; set; } = string.Empty;
        public int Timeout { get; set; }
        public bool EnableFeature { get; set; }
    }
}