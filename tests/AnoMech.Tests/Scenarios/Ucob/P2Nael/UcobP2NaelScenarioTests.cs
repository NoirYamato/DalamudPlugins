using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P2Nael;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: dragons Thunderwing north-east, Firehorn east, Iceclaw south, Tail of Darkness south-west and
// Fang of Light north-west (so the dives go north-east and east, then south, then south-west and north-west); the
// first line of every quote; the first cones on the cardinals and intercardinals, the second turned off them.
//
//    N  Heavensfall (6 s)          N+3.96 / N+8.09 the cone bars      N+5.5 / N+8.6 Meteor Streams
//    N+11.57 Dalamud Dive on the off tank, at (0, -8): she stays there to the divebombs
//    N+30.98 quote 1, Dynamo then Chariot at +5.1 / +8.2      N+39.7 the first Dooms (6 s and 10 s from N+40.8)
//    N+59.33 quote 2, Beam then Chariot                        N+92.66 quote 3, Raven Dive then Chariot
//    D = N+131.25 quote 4 (Meteor Streams at D+14.7, Dalamud Dive at D+17.7); markers at D, D+4.02, D+8.02
public class UcobP2NaelScenarioTests
{
    private static void Pin(UcobP2NaelStateOverrides o)
    {
        (o.Quote1, o.Quote2, o.Quote3, o.Quote4) = (UcobP2QuoteLine.A, UcobP2QuoteLine.A, UcobP2QuoteLine.A, UcobP2QuoteLine.A);
        o.DragonsPin = new Dictionary<UcobDragon, int>
        {
            [UcobDragon.Thunderwing] = 1, [UcobDragon.Firehorn] = 2, [UcobDragon.Iceclaw] = 4,
            [UcobDragon.TailOfDarkness] = 5, [UcobDragon.FangOfLight] = 7,
        };
        o.MeteorStreams = [[MainTank, RegenHealer, MeleeDpsA, PhysRangedDps], [OffTank, ShieldHealer, MeleeDpsB, CasterDps]];
        o.Thunders = [[MeleeDpsB, CasterDps], [MainTank, OffTank], [RegenHealer, ShieldHealer], [MeleeDpsA, PhysRangedDps]];
        o.Dooms = [[MeleeDpsA, CasterDps], [RegenHealer, MeleeDpsB, PhysRangedDps], [ShieldHealer, MainTank, OffTank]];
        o.Fires = [MeleeDpsB, CasterDps, RegenHealer, ShieldHealer];
        o.Ices = [PerRole.All, PerRole.All.Reverse().ToList(), PerRole.All];
        o.Wings = [RegenHealer, MeleeDpsB, PhysRangedDps, ShieldHealer, CasterDps, MeleeDpsA, RegenHealer, MainTank];
        o.Beams = [RegenHealer, MeleeDpsA, CasterDps];
        o.RavenDive = PhysRangedDps;
        o.DiveMarkers = [MeleeDpsA, CasterDps, ShieldHealer, MeleeDpsB, PhysRangedDps, RegenHealer, MainTank, OffTank];
        o.ConesOffset = [false, true];
    }

    private static NegativeRun<UcobP2NaelScenario> Nael(PartyRole player, Action<UcobP2NaelStateOverrides>? set = null)
        => Negative<UcobP2NaelScenario>(player)
            .Overrides<UcobP2NaelStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static readonly Vector2 Her = new(0f, -8f);

    // ---- Heavensfall to Bahamut's Favor

    [Test]
    public void HeavensfallThrowsWhoeverStandsNearTheWallIntoIt()
        => Nael(MeleeDpsA)
            .TeleportAt(N - 1f, to: new(0f, 15f))
            .ShouldKill(TheEnvironment, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingOnAThermionicBurstLineKills()
        => Nael(MeleeDpsA)
            .TeleportAt(ConeBarsAt[0] + 1f, to: new(0f, 10f))
            .ShouldKill(ActionId.ThermionicBurst, MeleeDpsA);

    // The first set's Meteor Stream on the player lands on the caster beside it.
    [Test]
    public void TwoPlayersInOneMeteorStreamDie()
        => Nael(MeleeDpsA)
            .TeleportAt(MeteorStreamsAt[0] - 0.5f, to: new(17.55f, 8.3f))
            .ShouldKill(ActionId.MeteorStream, CasterDps);

    [Test]
    public void ANonTankUnderTheFirstDalamudDiveDies()
        => Nael(RegenHealer)
            .TeleportAt(DalamudDiveAt - 0.5f, to: Her + new Vector2(0f, 0.5f))
            .ShouldKill(ActionId.DalamudDive, RegenHealer);

    // ---- Her quotes

    [Test]
    public void LunarDynamoCatchesWhoeverStandsAwayFromHer()
        => Nael(MeleeDpsA)
            .TeleportAt(QuoteAt[0] + QuoteFirstMoveAfter - 1f, to: new(0f, 4f))
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    [Test]
    public void IronChariotCatchesWhoeverStandsUnderHer()
        => Nael(MeleeDpsA)
            .TeleportAt(QuoteAt[0] + QuoteSecondMoveAfter - 1f, to: Her + new Vector2(0f, 2f))
            .ShouldKill(ActionId.IronChariot, MeleeDpsA);

    // The player walks off the second quote's Beam: the seven left share it and die.
    [Test]
    public void OneShortOfTheThermionicBeamKillsTheStack()
        => Nael(PhysRangedDps)
            .TeleportAt(QuoteAt[1] + QuoteFirstMoveAfter - 1f, to: new(0f, 10f))
            .ShouldKill(ActionId.ThermionicBeam, AllBut(PhysRangedDps));

    // The player stands on the physical ranged as the third quote's Raven Dive lands on it.
    [Test]
    public void RavenDiveKillsWhoeverShares()
        => Nael(MeleeDpsA)
            .FreezeAt(QuoteAt[2] + QuoteFirstMoveAfter - 0.6f)
            .At(QuoteAt[2] + QuoteFirstMoveAfter - 0.3f, p => Stand(p, MeleeDpsA, p.Member(PhysRangedDps)!.Position))
            .ShouldKill(ActionId.RavenDive, MeleeDpsA);

    // ---- The dragons' marks

    [Test]
    public void ADoomNotCleansedInAPatchOfLightKills()
        => Nael(MeleeDpsA)
            .TeleportAt(DeathstormsAt[0] + DoomAfterDeathstorm + 0.2f, to: new(0f, 10f))
            .ShouldDieOfStatus(StatusId.Doom, MeleeDpsA);

    // The player is marked Firescorched just before the first Fire, which the whole party takes.
    [Test]
    public void AFireballOnAFirescorchedPlayerKills()
        => Nael(MeleeDpsA)
            .FreezeAt(FiresAt[0] - 1f)
            .At(FiresAt[0] - 0.5f, p => p.Member(MeleeDpsA)!.AddStatus(StatusId.Firescorched, 60f))
            .ShouldKill(ActionId.NaelFireball, MeleeDpsA)
            .ShouldKillNoOneElse();

    // The main tank's Iceball is the first of the first sequence.
    [Test]
    public void AnIceballOnAnIcebittenPlayerKills()
        => Nael(MainTank)
            .At(IcesAt[0][0] - 0.5f, p => p.Member(MainTank)!.AddStatus(StatusId.Icebitten, 60f))
            .ShouldKill(ActionId.Iceball, MainTank);

    // The first Wings of Salvation picks the regen healer, who stays where it was picked.
    [Test]
    public void StandingInWingsOfSalvationAsItLandsKills()
        => Nael(RegenHealer)
            .FreezeAt(WingsBarsAt[0][0] - 0.5f)
            .ShouldKill(ActionId.WingsOfSalvation, RegenHealer);

    // ---- Ravensbeak

    // The off tank never provokes after Ravensbeak, waiting on the tank's spot under her: the last Bahamut's Claw
    // lands on the main tank's vulnerability.
    [Test]
    public void TheLastClawOnTheRavensbeakTankKillsIt()
        => Nael(OffTank)
            .FreezeAt(RavensbeakBarAt + 1f)
            .TeleportAt(RavensbeakBarAt + 2f, to: Her + new Vector2(0f, 2.95f))
            .ShouldKill(ActionId.BahamutsClaw, MainTank);

    // ---- The divebombs

    // The first dive's north-east dragon flies through the first marked player on D and on down the east rim, where
    // the player waits past D, out of the east dragon's line.
    [Test]
    public void StandingInAnotherPlayersDivebombLineKills()
        => Nael(RegenHealer)
            .TeleportAt(CauterizeBarsAt[0] + 3.2f, to: new(19.5f, 6f))
            .ShouldKill(ActionId.CauterizeFirst + (uint)UcobDragon.Thunderwing, RegenHealer)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInAHypernovaPuddleBleedsToDeath()
        => Nael(RegenHealer)
            .TeleportAt(HypernovasAt[0] + HypernovaPuddleAfter + 1.5f, to: new(19.3f, -7.2f))
            .ShouldDieOfStatus(StatusId.Bleeding, RegenHealer);

    // The fourth quote's second line: whoever stays on her tank as she dives on it dies.
    [Test]
    public void ANonTankUnderTheLastDalamudDiveDies()
        => Nael(RegenHealer, o => o.Quote4 = UcobP2QuoteLine.B)
            .FreezeAt(QuoteFourMovesAt[0] - 0.6f)
            .At(QuoteFourMovesAt[0] - 0.3f, p => Stand(p, RegenHealer, p.Member(OffTank)!.Position + new Vector3(0.5f, 0f, 0f)))
            .ShouldKill(ActionId.DalamudDive, RegenHealer);

    // ---- The whole phase

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    [TestCase(MeleeDpsA)]
    [TestCase(MeleeDpsB)]
    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void ThePhasePlaysOutWithTheBotsInEverySeat(PartyRole player)
    {
        for (var i = 0; i < 15; i++)
        {
            var seed = Random.Shared.Next();
            var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Passed, $"seed {seed}: {run}");
            Assert.That(run.Elapsed, Is.GreaterThan(SheFalls), $"seed {seed}: {run}");
        }
    }

    [Test]
    public void ThePinnedRollsPlayOutWithTheBots()
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UcobP2NaelStateOverrides)o),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(SheFalls), run.ToString);
    }

    // Her quotes print as chat lines, one per quote.
    [Test]
    public void EachQuoteIsSaidOnce()
    {
        var said = new List<float>();
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UcobP2NaelStateOverrides)o),
            Probe = p =>
            {
                foreach (var at in QuoteAt)
                    if (p.Crossed(at + 0.1f)) said.Add(p.Chat.Count);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(said, Has.Count.EqualTo(4));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector3 at)
    {
        var member = p.Member(role)!;
        member.StopMoving();
        member.SetPosition(new Placement(at with { Y = 0f }, member.Rotation));
    }
}
