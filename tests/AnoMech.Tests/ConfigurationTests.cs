using System.Numerics;
using AnoMech.Multiplayer;
using AnoMech.Network;
using Newtonsoft.Json;

namespace AnoMech.Tests;

public class ConfigurationTests
{
    [Test]
    public void PasswordSavedBeforeOriginsBindsToTheSavedRelay()
    {
        var config = new Configuration { RelayServerUrl = "relay.example.com", RelayAccessToken = "secret" };
        Assert.That(config.TokenForRelay("relay.example.com"), Is.EqualTo("secret"));
        Assert.That(config.RelayTokenOrigin, Is.EqualTo("wss://relay.example.com:443"));
    }

    [TestCase("wss://relay.example.com/path", "secret")]
    [TestCase("other.example.com", "")]
    [TestCase("relay.example.com:8443", "")]
    [TestCase("ws://relay.example.com:443", "")]
    [TestCase("not a url ::", "")]
    public void SavedPasswordOnlyReturnedForTheRelayItWasEnteredFor(string url, string expected)
    {
        var config = new Configuration { RelayServerUrl = "relay.example.com", RelayAccessToken = "secret" };
        Assert.That(config.TokenForRelay(url), Is.EqualTo(expected));
    }

    [Test]
    public void ActiveServerFollowsTheChoice()
    {
        var config = new Configuration { RelayServerUrl = " relay.example.com " };
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo(DefaultRelay.Url));
        config.UseCustomRelay = true;
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo("relay.example.com"));
    }

    [Test]
    public void PerInstallCredentialIsStable()
    {
        var config = new Configuration();
        var first = config.EnsurePeerSecret();
        Assert.That(RelayWire.IsValidSecret(first));
        Assert.That(config.EnsurePeerSecret(), Is.EqualTo(first));
    }

    [Test]
    public void AutoCollapseIsOnInANewConfig()
    {
        var config = new Configuration();
        Assert.That(config.AutoCollapseWhileRunning, Is.True);
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.AutoCollapseWhileRunning, Is.True);
        Assert.That(config.NoirMechVersion, Is.EqualTo(Configuration.CurrentNoirMechVersion));
    }

    [Test]
    public void AnOlderConfigsAutoCollapseOffIsTurnedOnOnce()
    {
        var config = new Configuration { AutoCollapseWhileRunning = false };
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.AutoCollapseWhileRunning, Is.True);

        config.AutoCollapseWhileRunning = false;
        Assert.That(config.Upgrade(), Is.False);
        Assert.That(config.AutoCollapseWhileRunning, Is.False);
    }

    [Test]
    public void TheFightsBgmPlaysInANewConfig()
    {
        var config = new Configuration();
        Assert.That(config.SuppressBgm, Is.False);
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.SuppressBgm, Is.False);
    }

    [Test]
    public void AnOlderConfigsSuppressedBgmIsTurnedOffOnce()
    {
        var config = new Configuration { NoirMechVersion = 1, SuppressBgm = true, AutoCollapseWhileRunning = false };
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.SuppressBgm, Is.False);
        Assert.That(config.AutoCollapseWhileRunning, Is.False, "version 1 already had its auto-collapse turned on once");
        Assert.That(config.NoirMechVersion, Is.EqualTo(Configuration.CurrentNoirMechVersion));

        config.SuppressBgm = true;
        Assert.That(config.Upgrade(), Is.False);
        Assert.That(config.SuppressBgm, Is.True);
    }

    [Test]
    public void AConfigFromBeforeNoirMechsVersionGetsBothUpgrades()
    {
        var config = new Configuration { SuppressBgm = true, AutoCollapseWhileRunning = false };
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.SuppressBgm, Is.False);
        Assert.That(config.AutoCollapseWhileRunning, Is.True);
    }

    [TestCase("The Omega Protocol — P6 Gauntlet", "The Omega Protocol — P6 Alpha Omega")]
    [TestCase("The Omega Protocol — P3 Hello World", "The Omega Protocol — P3 Omega Reconfigured")]
    [TestCase("The Omega Protocol — P5 Sigma", "The Omega Protocol — P5 Run: Dynamis")]
    public void TheLastPickFollowsItsEntrysNewNameOnAnUpToDateConfig(string kept, string now)
    {
        var config = new Configuration { NoirMechVersion = Configuration.CurrentNoirMechVersion, LastSelectedScenario = kept };
        Assert.That(config.Upgrade(), Is.True);
        Assert.That(config.LastSelectedScenario, Is.EqualTo(now));
        Assert.That(config.Upgrade(), Is.False);
        Assert.That(config.LastSelectedScenario, Is.EqualTo(now));
    }

    [Test]
    public void ALastPickNoRenameTouchesIsLeftAlone()
    {
        const string pick = "The Epic of Alexander (Ultimate) — P2 BJCC";
        var config = new Configuration { NoirMechVersion = Configuration.CurrentNoirMechVersion, LastSelectedScenario = pick };
        Assert.That(config.Upgrade(), Is.False);
        Assert.That(config.LastSelectedScenario, Is.EqualTo(pick));
    }

    // Saved as Dalamud saves a plugin's config.
    [Test]
    public void TheCompactRowsSpotIsKeptAcrossRestarts()
    {
        var settings = new JsonSerializerSettings
        {
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            TypeNameHandling = TypeNameHandling.Objects,
        };
        Assert.That(new Configuration().CompactRunViewSpot, Is.Null);

        var saved = JsonConvert.SerializeObject(new Configuration { CompactRunViewSpot = new Vector2(912.5f, 64f) }, Formatting.Indented, settings);

        Assert.That(JsonConvert.DeserializeObject<Configuration>(saved, settings)!.CompactRunViewSpot, Is.EqualTo(new Vector2(912.5f, 64f)));
    }

    [Test]
    public void InvalidSavedCredentialIsReplaced()
    {
        var config = new Configuration { PeerSecret = "tampered" };
        Assert.That(RelayWire.IsValidSecret(config.EnsurePeerSecret()));
        Assert.That(config.PeerSecret, Is.Not.EqualTo("tampered"));
    }
}
