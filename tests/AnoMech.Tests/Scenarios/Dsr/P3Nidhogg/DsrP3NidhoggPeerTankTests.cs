using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Tests;

// A human main tank who takes both Soul Tethers in the middle of the arena, in a session. Its own game plays its
// invulnerability; the host's bot off tank leaves it both under one, and otherwise takes one of them back.
public class DsrP3NidhoggPeerTankTests
{
    private const uint Holmgang = 43;
    private const double PartStarts = 68.08;

    [Test]
    public void ItKeepsBothSoulTethersUnderItsInvulnerabilityAsHostOrPeer([Values] bool asHost, [Values] bool presses)
    {
        var tank = new PlayerSeat(PartyRole.MainTank, BotControlled: false);
        var bot = new PlayerSeat(PartyRole.MeleeDpsA);
        List<(double, int, Action<TestClient>)> inputs = [];
        void At(double clock, Action<SimCharacter, TestClient> act)
            => inputs.Add((clock - PartStarts, asHost ? 0 : 1, c => act(c.Game.World.Party.Player!, c)));
        void Stand(double clock, float x, float z) => At(clock, (me, _) => me.SetPosition(new Vector3(x, 0f, z)));
        void Cross(double clock, bool nidhoggs) => At(clock, (me, c) =>
        {
            var tether = SoulTethers(c).Single(t => ((SimEnemy)t.A!).BNpcBaseId == DsrActors.Nidhogg.BNpcBaseId == nidhoggs);
            me.SetPosition(Vector3.Lerp(tether.A!.Position, tether.B!.Position, 0.3f));
        });

        Stand(70.3, 0f, 6f);
        Stand(74.5, 8f, -8f);
        Cross(80.6, nidhoggs: true);
        if (presses) At(81.0, (me, c) => c.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, Holmgang, me.GameObjectId)));
        Cross(81.6, nidhoggs: false);
        Stand(82.4, 0.1f, 1f);
        Stand(88.0, 0f, 5.4f);
        Stand(108.3, 9f, -1f);
        PartyRole[] holders = [];
        inputs.Add((87.1 - PartStarts, 0, c => holders = SoulTethers(c).Select(t => ((ISimPartyMember)t.B!).Role).Order().ToArray()));

        var run = MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), 0, 1, asHost ? tank : bot, [asHost ? bot : tank], inputs: inputs, configure: c =>
        {
            var overrides = (DsrP3NidhoggStateOverrides)c.Game.Catalog.Scenarios.OfType<DsrP3NidhoggScenario>().Single().SettingsOverrides!;
            overrides.StartFrom = DsrP3NidhoggPart.Drachenlance;
            overrides.CounterTowerShape = 0;
            overrides.TetherTower = 1;
            overrides.FirstDrachenlanceTarget = PartyRole.MeleeDpsB;
            overrides.Order[PartyRole.MeleeDpsB] = 3;
        });

        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
        Assert.That(holders, Is.EqualTo(new[] { PartyRole.MainTank, presses ? PartyRole.MainTank : PartyRole.OffTank }), "who holds them as they go off");
    }

    // Nobody starts in a tank's seat off a tank's job.
    [Test]
    public void TheHostWantsMitigationOfAPeerOnATanksJob()
    {
        bool? told = null;
        MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.MainTank)],
            inputs: [(1, 0, c =>
            {
                var peer = c.Game.World.Party.Get(PartyRole.MainTank);
                Assert.That(peer, Is.InstanceOf<SimNetworkPuppet>());
                told = TankPresses.OnATankJob(peer!);
            })],
            configure: c => ((DsrP3NidhoggStateOverrides)c.Game.Catalog.Scenarios.OfType<DsrP3NidhoggScenario>().Single().SettingsOverrides!).StartFrom = DsrP3NidhoggPart.LastStand);
        Assert.That(told, Is.True);
    }

    private static IEnumerable<SimTether> SoulTethers(TestClient client)
        => client.Game.World.Children.OfType<SimTether>().Where(tether => tether is { IsActive: true, A: SimEnemy, TetherId: TetherId.SoulTether });
}
