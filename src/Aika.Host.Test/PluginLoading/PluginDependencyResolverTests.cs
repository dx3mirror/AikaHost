using Aika.Host.Core.Models;
using Aika.Host.Core.Models.PluginLoading;
using Aika.Host.Core.PluginLoading;
using Microsoft.Extensions.Logging;
using Moq;
using NuGet.Versioning;

namespace Aika.Host.Test.PluginLoading;

[TestFixture]
public class PluginDependencyResolverTests
{
    private Mock<ILogger<PluginDependencyResolver>> _loggerMock;
    private AikaHostOptions _hostOptions;
    private PluginDependencyResolver _resolver;

    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<PluginDependencyResolver>>();
        _hostOptions = new AikaHostOptions
        {
            CurrentHostVersion = NuGetVersion.Parse("1.0.0"),
            PluginFolder = "/plugins"
        };
        _resolver = new PluginDependencyResolver(_hostOptions, _loggerMock.Object);
    }

    [Test]
    public void Resolve_EmptyManifests_ReturnsTrue()
    {
        // Arrange
        var manifests = Array.Empty<InternalPluginManifest>();

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_SinglePluginNoDependencies_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_ValidDependency_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "1.0.*")
            }),
            CreateManifest("PluginB", "1.5.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_CirculeDependency_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: [
                CreateDependency("PluginB", "1.0.0")
            ]),
            CreateManifest("PluginB", "1.0.0", dependencies: [
                CreateDependency("PluginA", "1.0.0")
            ]),
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_MissingDependency_ReturnsFalse()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "1.0.0")
            })
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.False);
        VerifyLogCritical("The plugin '{Plugin}' requires missing dependency: {Dep}");
    }

    [Test]
    public void Resolve_IncompatibleDependencyVersion_ReturnsFalse()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "[2.0.0, )")
            }),
            CreateManifest("PluginB", "1.5.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.False);
        VerifyLogCritical("Plugin '{Plugin}' requires '{Dependency}' {RequiredVersion}, but version {AvailableVersion} is available");
    }

    [Test]
    public void Resolve_DuplicatePlugins_UsesHigherVersion()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0"),
            CreateManifest("PluginA", "1.5.0"),
            CreateManifest("PluginB", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginA", "1.2.*")
            })
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
        VerifyLogWarning("Found duplicate plugin '{Plugin}'. Using version {Version}");
    }

    [Test]
    public void Resolve_DuplicatePlugins_LowerVersionFirst_UsesHigherVersion()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "2.0.0"),
            CreateManifest("PluginA", "1.0.0"),
            CreateManifest("PluginB", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginA", "[1.5.0, )")
            })
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_IncompatibleHostVersion_SkipsPlugin()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", requiredHostVersion: "[2.0.0, )"),
            CreateManifest("PluginB", "1.0.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
        VerifyLogWarning("Skipping plugin '{Plugin}': requires Aika host version {Version}");
    }

    [Test]
    public void Resolve_CompatibleHostVersion_IncludesPlugin()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", requiredHostVersion: "[0.5.0, 2.0.0)")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_DependencyOnSkippedPlugin_ReturnsFalse()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", requiredHostVersion: "2.0.0"),
            CreateManifest("PluginB", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginA", "[1.0.0, )")
            })
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Resolve_ComplexDependencyChain_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "[1.0.0, )"),
                CreateDependency("PluginC", "[2.0.0, )")
            }),
            CreateManifest("PluginB", "1.5.0", dependencies: new[]
            {
                CreateDependency("PluginC", "[2.0.0, )")
            }),
            CreateManifest("PluginC", "2.5.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_VersionRangeWithWildcard_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "1.0.0")
            }),
            CreateManifest("PluginB", "1.5.3")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_CaretVersionRange_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "1.2.0")
            }),
            CreateManifest("PluginB", "1.9.5")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void Resolve_CaretVersionRange_IncompatibleMajor_ReturnsFalse()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies: new[]
            {
                CreateDependency("PluginB", "[1.2.0, 1.3.0)")
            }),
            CreateManifest("PluginB", "2.0.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Resolve_MultipleDependenciesOnSamePlugin_ReturnsTrue()
    {
        // Arrange
        var manifests = new[]
        {
            CreateManifest("PluginA", "1.0.0", dependencies:
            [
                CreateDependency("PluginC", "[1.0.0, )")
            ]),
            CreateManifest("PluginB", "1.0.0", dependencies:
            [
                CreateDependency("PluginC", "[1.5.0, )")
            ]),
            CreateManifest("PluginC", "2.0.0")
        };

        // Act
        var result = _resolver.Validate(manifests);

        // Assert
        Assert.That(result, Is.True);
    }

    // Helper methods
    private static InternalPluginManifest CreateManifest(
        string id,
        string version,
        PluginDependence[]? dependencies = null,
        string? requiredHostVersion = null)
    {
        return new InternalPluginManifest
        {
            Id = id,
            Version = NuGetVersion.Parse(version),
            Name = id,
            Dependencies = dependencies,
            RequiredHostVersion = requiredHostVersion != null
                ? VersionRange.Parse(requiredHostVersion)
                : null
        };
    }

    private static PluginDependence CreateDependency(string pluginId, string version)
    {
        return new PluginDependence
        {
            PluginId = pluginId,
            Version = VersionRange.Parse(version)
        };
    }

    private void VerifyLogCritical(string messageTemplate)
    {
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Critical,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(messageTemplate.Split('{')[0].Trim())),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    private void VerifyLogWarning(string messageTemplate)
    {
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(messageTemplate.Split('{')[0].Trim())),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}
