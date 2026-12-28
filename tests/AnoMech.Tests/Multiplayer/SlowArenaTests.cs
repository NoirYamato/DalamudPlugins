using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P3Nidhogg;

namespace AnoMech.Tests;

// A session's run starts for everyone once the slowest player's arena is there, and a run called off before that keeps nobody.
public class SlowArenaTests
{
    private static int Frames(float seconds) => (int)(seconds * TestRelay.Perfect.PeerFps);

    private static MultiplayerRun Play(Action<TestClient> configure, (double At, int Client, Action<TestClient> Input)[]? inputs = null)
        => MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.MainTank)],
            immortal: true, configure: configure, inputs: inputs);

    private static void After(double seconds, Action action) => Plugin.Framework.RunOnTick(action, TimeSpan.FromSeconds(seconds));

    [TestCase(0f, 0f)]
    [TestCase(12f, 0f)]
    [TestCase(0f, 12f)]
    public void ARunStartsWithEveryPlayersArenaThere(float hostLoad, float peerLoad)
    {
        var loadedAtTheStart = new Dictionary<string, bool>();
        var run = Play(client =>
        {
            client.Fake.Zone.LoadFrames = Frames(client.IsHost ? hostLoad : peerLoad);
            client.Game.RunStarted += (_, _) => loadedAtTheStart[client.Name] = client.Fake.Zone.HasLoaded;
        }, [(3, 0, host => host.Game.Leave())]);

        Assert.That(run.Failure, Is.Null);
        Assert.That(loadedAtTheStart, Is.EquivalentTo(new Dictionary<string, bool> { ["Host"] = true, ["Peer1"] = true }));
    }

    // The peer's arena is still loading as the host leaves; the peer is let go at once, not once it has loaded.
    [Test]
    public void AHostWhoLeavesTakesAPeerStillLoadingAlong()
    {
        bool? inTheArena = null, backInTheInn = null;
        Play(client =>
        {
            client.Fake.Zone.LoadFrames = Frames(25f);
            client.Do(() =>
            {
                if (client.IsHost) After(8, () => client.Game.Leave());
                else
                {
                    After(7.5, () => { inTheArena = client.Fake.Zone.IsActive && client.Game.StageAwaitsArena; });
                    After(10, () => { backInTheInn = client.Fake.Zone.IsInInn() && client.Game.Zone is null; });
                }
            });
        });

        Assert.That(inTheArena, Is.True, "nothing was loading as the host left");
        Assert.That(backInTheInn, Is.True, "kept in the arena");
    }
}
