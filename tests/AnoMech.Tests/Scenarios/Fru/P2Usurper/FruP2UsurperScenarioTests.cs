using System.Globalization;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using AnoMech.Scenarios.Fru.P2Usurper;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: Axe Kick, Twin Stillness, the first icicles N/S, Frigid Stone on the supports, the reflection north at
// (0, -10) and the gaze east at (20, 0); the blue mirror north with the reds either side of it; both Banishes as
// pairs on the supports; R1 and H1 bait the hammers, the chains run H2-MT-OT-M2-M1-R2, H2 and MT carry the Weight of
// Light, MT OT H2 R2 start steeped, the north orbs go first; the crystals of light fall N, E, S, W.
//
//   44.63 Axe Kick from (0, 0). 47.27 Frigid Stone on MT (-13.3, -13.2), OT (13.6, -13.2), H1 (-13.2, 13.3), H2
//         (13.2, 13.3); icicles (0, ±16) at 47.33, the intercards at 51.38, (±16, 0) at 55.38.
//   51.57 Heavenly Strike from (0, 0). 54.02 Frigid Needle on the stones' spots.
//   55.67 Sinbound Holy x4, 1.57 s apart: H1 MT M1 R1 from (0.1, -18.2), H2 OT M2 R2 from (0.2, 18.0).
//   64.02 Shining Armor's gaze from (20, 0). 70.17 Twin Stillness' front cleave from (0, -10) facing south, 72.60
//         its back one.
//  106.93 her Scythe Kick from (0, 8); the blue mirror's at 107.28 from (0, -20), the reds' at 116.98 from
//         (±14.1, -14.1). 123.48 Banish pairs: MT+M2 (-7.3, -13.0), OT+M1 (-13.2, -7.4); as spreads MT
//         (-9.6, -14.0), OT (-14.1, -9.6).
//  140.71 Luminous Hammer x5, 1.58 s apart: R1 from (0, 9.9), H1 from (0.1, -10.1). 143.62 curses; 143.86 towers:
//         OT (-13.9, -8), MT (0, 16), H2 (13.9, -8), R2 (-13.9, 8), M1 (0, -16), M2 (13.9, 8).
//  149.86 Powerful Light on OT with H2 M1 R1 at (4.5, -18.3), on MT with H1 M2 R2 at (-4.4, 18.2). 152.01 Burst at
//         (0, -16) (13.9, 8) (-13.9, 8), 154.97 at the others. 158.66 the centre tower: H1 M1 M2 R1.
//  161.95 Banish pairs: MT+R1 (-3.2, -7.2); as spreads MT (-0.2, -8.3), OT (8.5, 0.2). 170.80 House of Light from
//         (0, 0) at everyone, MT north and OT east.
//  221.0 Sinbound Blizzard III aimed at R1 (-5.4, -9.1) from (-5.7, -5.7), at 224.02. 225.32 the second Hiemal
//         Storm on MT (4.5, -18.0), at 228.34.
public class FruP2UsurperScenarioTests
{
    private static NegativeRun<FruP2UsurperScenario> Usurper(PartyRole player, Action<FruP2UsurperStateOverrides>? tweak = null)
        => Negative<FruP2UsurperScenario>(player)
            .Overrides<FruP2UsurperStateOverrides>(o =>
            {
                Pinned(o);
                tweak?.Invoke(o);
            });

    private static void Pinned(FruP2UsurperStateOverrides o)
    {
        o.Axe = true;
        o.Stillness = true;
        o.FirstIcicle = 0;
        o.SupportsMarked = true;
        o.ReflectionOctant = 0;
        o.GazeOctant = 2;
        o.BlueMirror = 0;
        o.RedMirrors = FruP2RedMirrors.EitherSideOfBlue;
        o.FirstBanish = FruP2Banish.Pairs;
        o.FirstBanishOnSupportsPin = true;
        o.NorthOrbsFirst = true;
        o.SecondBanish = FruP2Banish.Pairs;
        o.SecondBanishOnSupportsPin = true;
        foreach (var role in PerRole.All)
            o.Duty[role] = role is PhysRangedDps or RegenHealer ? LightRampantDuty.Bait : LightRampantDuty.Tether;
        o.WeightSlotPin = 0;
        o.InitiallySteepedPin = [MainTank, OffTank, ShieldHealer, CasterDps];
        o.LightCrystalsFallPin = [0, 2, 4, 6];
    }

    [Test]
    public void StayingInForAxeKickDies()
        => Usurper(MainTank)
            .TeleportAt(44.3f, to: new(0, 10))
            .ShouldKill(ActionId.AxeKick, MainTank);

    [Test]
    public void StayingOutForScytheKickDies()
        => Usurper(MainTank, o => o.Axe = false)
            .TeleportAt(44.3f, to: new(0, 15))
            .ShouldKill(ActionId.ScytheKick, MainTank);

    [TestCase(47.15f, 0f, -16f)]
    [TestCase(55.2f, 16f, 0f)]
    public void StandingUnderAnIcicleDies(float at, float x, float z)
        => Usurper(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.IcicleImpact, MeleeDpsA);

    [Test]
    public void FrigidStonesStackedDie()
        => Usurper(MainTank)
            .TeleportAt(47.1f, to: new(13.6f, -13.2f))
            .ShouldKill(ActionId.FrigidStone, MainTank, OffTank);

    // The cross runs through the star's centre too, and goes off before the circle.
    [Test]
    public void StandingOnAFrigidNeedleStarDies()
        => Usurper(MainTank)
            .TeleportAt(53.9f, to: new(-13.3f, -13.2f))
            .ShouldKill(ActionId.FrigidNeedleCross, MainTank);

    [Test]
    public void HeavenlyStrikeIntoTheWallDies()
        => Usurper(MainTank)
            .TeleportAt(51.4f, to: new(0, -12))
            .ShouldKill(TheEnvironment, MainTank);

    [Test]
    public void SinboundHolyShortABodyKillsItsStack()
        => Usurper(MainTank)
            .TeleportAt(55.5f, to: new(0, 0))
            .ShouldKill(ActionId.SinboundHoly, RegenHealer, MeleeDpsA, PhysRangedDps);

    [Test]
    public void SteppingInAHolyPuddleBleedsOut()
        => Usurper(MainTank)
            .TeleportAt(60.5f, to: new(0.1f, -18.2f))
            .ShouldDieOfStatus(StatusId.Bleeding, MainTank);

    [Test]
    public void LookingAtShiningArmorDies()
        => Usurper(MainTank)
            .TeleportAt(63.8f, to: new(10, 0), facing: MathF.PI / 2f)
            .ShouldKill(ActionId.ShiningArmor, MainTank);

    [TestCase(true, 69.9f, 0f, 0f, ActionId.TwinStillnessFirst)]
    [TestCase(true, 72.3f, 0f, -17f, ActionId.TwinStillnessSecond)]
    [TestCase(false, 69.9f, 0f, -17f, ActionId.TwinSilenceFirst)]
    [TestCase(false, 72.3f, 0f, 0f, ActionId.TwinSilenceSecond)]
    public void ATwinCleaveCatchesTheWrongSide(bool stillness, float at, float x, float z, uint cleave)
        => Usurper(MainTank, o => o.Stillness = stillness)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(cleave, MainTank);

    // The line goes at the one her sign names, so when that one leaves the stack it leaves the stack too.
    [Test]
    public void TheOneHallowedRayNamesTakesItAloneAwayFromTheStack()
        => Usurper(MainTank, o => o.HallowedRayPin = MainTank)
            .TeleportAt(83.5f, to: new(0, -3))
            .ShouldKill(P2ActionId.HallowedRay, MainTank);

    // Someone else nearer to her than the stack doesn't draw it off.
    [Test]
    public void HallowedRayStaysOnTheOneItNamesWhoeverStandsNearer()
    {
        var hit = TheRay(ShieldHealer, new Takeover(83.5f, new(0, -3))).Hit;

        Assert.That(hit, Is.EquivalentTo(AllBut(MainTank)));
    }

    // Her sign stands over her and names the one the line goes at (without a name it runs from her to herself, under her
    // feet). She fires it herself, her beam along her own facing (the game plays a helper's beam on a model no one sees),
    // and it runs down the whole stack.
    [Test]
    public void HallowedRayIsHerOwnBeamAtTheOneItsSignNames([Values] PartyRole named)
    {
        var ray = TheRay(named);

        Assert.Multiple(() =>
        {
            Assert.That(ray.SignOver, Is.EqualTo(ray.Her), "the sign is over her");
            Assert.That(ray.SignNames, Is.EqualTo(named), "whom it names");
            Assert.That(ray.Caster, Is.EqualTo(ray.Her), "she fires it herself");
            Assert.That(ray.Hit, Is.EquivalentTo(PerRole.All), "the whole party in it");
            Assert.That(ray.OffTheNamed, Is.LessThan(0.01f), "her model faces the one it names as it goes out");
        });
    }

    [Test]
    public void HallowedRayCanGoAtAnyone()
        => Assert.That(Enumerable.Range(0, 200).Select(seed => new FruP2UsurperState(new Rng(seed), MainTank, new(), null).HallowedRay).Distinct(),
            Is.EquivalentTo(PerRole.All));

    private sealed record Ray(string Her, string? SignOver, PartyRole? SignNames, string? Caster, IReadOnlyList<PartyRole> Hit, float OffTheNamed);

    // The Hallowed Ray of a pinned run on `named`; `player` moves the main tank, the player's seat.
    private static Ray TheRay(PartyRole named, Takeover? player = null)
    {
        Ray? ray = null;
        string? signOver = null;
        PartyRole? signNames = null;
        var seen = 0;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 85.5f,
            PlayerRole = MainTank,
            Takeovers = player is null ? [] : [player],
            Overrides = o =>
            {
                Pinned((FruP2UsurperStateOverrides)o);
                ((FruP2UsurperStateOverrides)o).HallowedRayPin = named;
            },
            Probe = p =>
            {
                PartyRole? Seat(string id) => PerRole.All.Where(seat => p.Member(seat)?.EntityId.ToString("X8") == id).Cast<PartyRole?>().FirstOrDefault();
                var rows = p.Fake.Timeline.Rows;
                for (; seen < rows.Count; seen++)
                {
                    var row = rows[seen];
                    if (row["kind"].StartsWith("ac") && row["id"] == "0x22" && row["p"].Split(',') is [var icon, var at, ..]
                        && Convert.ToUInt32(icon, 16) == P2LockonId.HallowedRay)
                        (signOver, signNames) = (row["actor"], Seat($"{Convert.ToUInt64(at, 16):X8}"));
                    if (row["kind"] != "ability" || row["id"] != P2ActionId.HallowedRay.ToString()) continue;
                    var her = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.UsurperP2);
                    var way = p.Member(named)!.Position - her.Position;
                    ray = new(her.EntityId.ToString("X8"), signOver, signNames, row["actor"],
                        row["targets"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Seat).OfType<PartyRole>().ToList(),
                        MathF.Abs(MathF.IEEERemainder(her.Proxy!.Rotation - MathF.Atan2(way.X, way.Z), MathF.Tau)));
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(ray, Is.Not.Null, "Hallowed Ray went off");
        return ray!;
    }

    [Test]
    public void StandingAwayFromHerForHerScytheKickDies()
        => Usurper(MainTank)
            .TeleportAt(106.7f, to: new(0, 18))
            .ShouldKill(ActionId.ScytheKick, MainTank);

    [Test]
    public void StandingAwayFromTheBlueMirrorForItsScytheKickDies()
        => Usurper(MainTank)
            .TeleportAt(107.0f, to: new(0, -10))
            .ShouldKill(P2ActionId.ReflectedScytheKick, MainTank);

    [Test]
    public void StandingAwayFromARedMirrorForItsScytheKickDies()
        => Usurper(MainTank)
            .TeleportAt(116.7f, to: new(5, -5))
            .ShouldKill(P2ActionId.ReflectedScytheKickCast, MainTank);

    [Test]
    public void ABanishPairShortABodyKillsItsHolder()
        => Usurper(MeleeDpsB)
            .TeleportAt(123.2f, to: new(5, 5))
            .ShouldKill(ActionId.BanishPairs, MainTank);

    [Test]
    public void BanishSpreadsOverlappingDie()
        => Usurper(MainTank, o => o.FirstBanish = FruP2Banish.Spread)
            .TeleportAt(123.2f, to: new(-14.1f, -9.55f))
            .ShouldKill(ActionId.BanishSpread, MainTank, OffTank);

    [Test]
    public void HammerBaitersStackedDie()
        => Usurper(RegenHealer)
            .TeleportAt(140.3f, to: new(0f, 9.9f))
            .ShouldKill(ActionId.LuminousHammer, RegenHealer, PhysRangedDps);

    [Test]
    public void SteppingInAHammerPuddleBleedsOut()
        => Usurper(RegenHealer)
            .TeleportAt(144.0f, to: new(0.1f, -10.1f))
            .ShouldDieOfStatus(StatusId.Bleeding, RegenHealer);

    // Each soaker steps off along the rim, far enough from both chain partners to keep the curse whole.
    [TestCase(MeleeDpsA, -3.5f, -19.2f)]
    [TestCase(OffTank, -9.8f, -16.9f)]
    public void AnUnsoakedTowerWipes(PartyRole soaker, float x, float z)
        => Usurper(soaker)
            .TeleportAt(143.78f, to: new(x, z))
            .ShouldKill(ActionId.InescapableIllumination, PerRole.All);

    [Test]
    public void AFifthLightsteepedStackWipes()
        => Usurper(MainTank)
            .At(143.7f, p => p.Member(MainTank)!.AddStatus(StatusId.Lightsteeped, 30f, statusParam: (ushort)(4 - (p.Member(MainTank)!.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0))))
            .ShouldKill(ActionId.Lightsteep, PerRole.All);

    [Test]
    public void ACurseTooShortWipes()
        => Usurper(MainTank)
            .TeleportAt(146.4f, to: new(0, -17))
            .ShouldKill(ActionId.RefulgentFate, PerRole.All);

    // MT M2 R2 are chained, so their deaths snap the curses on the rest.
    [Test]
    public void PowerfulLightShortABodyKillsItsStack()
        => Usurper(RegenHealer)
            .TeleportAt(149.7f, to: new(0, 0))
            .ShouldKill(ActionId.PowerfulLight, MainTank, MeleeDpsB, CasterDps)
            .ShouldKill(ActionId.RefulgentFate, OffTank, ShieldHealer, MeleeDpsA, PhysRangedDps, RegenHealer);

    [TestCase(151.86f, 0f, -12f)]
    [TestCase(154.82f, 0f, 13f)]
    public void StandingInABurstDies(float at, float x, float z)
        => Usurper(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.Burst, MeleeDpsA);

    // The centre tower's own stack kills its three soakers; the tower then punishes the rest.
    [Test]
    public void TheCentreTowerShortABodyWipes()
        => Usurper(PhysRangedDps)
            .TeleportAt(158.5f, to: new(0, 10))
            .ShouldKill(ActionId.BrightHunger, RegenHealer, MeleeDpsA, MeleeDpsB)
            .ShouldKill(ActionId.InescapableIllumination, MainTank, OffTank, ShieldHealer, CasterDps, PhysRangedDps);

    [Test]
    public void TheSecondBanishPairShortABodyKillsItsHolder()
        => Usurper(PhysRangedDps)
            .TeleportAt(161.7f, to: new(0, -15))
            .ShouldKill(ActionId.BanishPairs, MainTank);

    [Test]
    public void TheSecondBanishSpreadsOverlappingDie()
        => Usurper(MainTank, o => o.SecondBanish = FruP2Banish.Spread)
            .TeleportAt(161.7f, to: new(8.5f, 0.05f))
            .ShouldKill(ActionId.BanishSpread, MainTank, OffTank);

    [Test]
    public void HouseOfLightOverlapDies()
        => Usurper(MainTank)
            .TeleportAt(170.6f, to: new(5, 0))
            .ShouldKill(ActionId.HouseOfLight, MainTank, OffTank);

    [Test]
    public void StayingInSinboundBlizzardsAimDies()
        => Usurper(PhysRangedDps)
            .FreezeAt(221.05f)
            .ShouldKill(P2ActionId.SinboundBlizzard, PhysRangedDps);

    // The first storm's spot lies in the cone aimed at R1, so the main tank waits on the second's.
    [Test]
    public void StayingWhereHiemalStormDropsDies()
        => Usurper(MainTank)
            .FreezeAt(225.5f)
            .ShouldKill(P2ActionId.HiemalStorm, MainTank);

    [Test]
    public void SheIsEncasedUnderTheVeilAndTheVeilTurnsVulnerableWithTheLastCrystal()
    {
        var (rows, usurper, veil) = Intermission();
        var shielded = StatusAt(rows, "status_gain", veil, P2StatusId.Invincibility);
        var vulnerable = StatusAt(rows, "status_gain", veil, P2StatusId.VulnerabilityDown);
        Assert.Multiple(() =>
        {
            Assert.That(StatusAt(rows, "status_gain", usurper, P2StatusId.Encased), Is.EqualTo(shielded - 9.64f).Within(0.05f));
            Assert.That(StatusAt(rows, "status_lose", usurper, P2StatusId.Encased), Is.EqualTo(shielded + 39.22f).Within(0.05f));
            Assert.That(vulnerable, Is.EqualTo(StatusAt(rows, "status_lose", veil, P2StatusId.Invincibility)).Within(0.01f));
            Assert.That(StatusAt(rows, "status_lose", veil, P2StatusId.VulnerabilityDown), Is.EqualTo(shielded + 39.18f).Within(0.05f));
        });
    }

    // The ice that grows and breaks is an animation of hers: whatever else she plays before its end cuts it short.
    [Test]
    public void HerIceGrowsAndBreaksOnceAbsoluteZerosBarIsOver()
    {
        var (rows, usurper, _) = Intermission();
        var hers = rows.Where(r => r["actor"] == usurper).ToList();
        var barEnds = hers.Where(r => r["kind"] == "ability" && r["id"] == $"{P2ActionId.AbsoluteZeroCast}").Select(At).Single();
        var ice = hers.Where(r => IsTimeline(r) && r["p"].StartsWith($"0x{P2TimelineId.IceGrowsAndBreaks:X}")).Select(At).Single();
        Assert.Multiple(() =>
        {
            Assert.That(ice, Is.GreaterThan(barEnds).And.LessThan(barEnds + 0.15f));
            Assert.That(hers.Where(r => r["kind"] is "cast" or "ability" || IsTimeline(r)).Where(r => At(r) > ice && At(r) < ice + 20f), Is.Empty);
            foreach (var hit in new[] { P2ActionId.AbsoluteZero, P2ActionId.SwellingFrost })
                Assert.That(rows.Where(r => r["kind"] == "ability" && r["id"] == $"{hit}").Select(r => r["actor"]).ToArray(),
                    Has.Length.EqualTo(1).And.None.EqualTo(usurper), $"{hit}'s caster");
        });
    }

    [Test]
    public void TheIceLeftInTheMiddleShowsAsHersIsGoneAndHerGlowComesOn()
    {
        var (rows, usurper, _) = Intermission();
        float Ice(uint flags) => rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{P2MapEffect.IntermissionIce}" && r["detail"].EndsWith($"flags=0x{flags:X}")).Select(At).Single();
        var hers = rows.Where(r => r["actor"] == usurper && IsTimeline(r)).Select(At).Single();
        var glow = rows.Single(r => r["kind"] == "status_gain" && r["actor"] == usurper && r["id"] == $"{P2StatusId.Encased}");
        Assert.Multiple(() =>
        {
            Assert.That(Ice(P2MapEffect.IntermissionIceShow), Is.EqualTo(hers + 15.9f).Within(0.05f));
            Assert.That(At(glow), Is.EqualTo(hers + 15.9f).Within(0.05f));
            Assert.That(glow["detail"], Does.EndWith("param=171"));
            Assert.That(Ice(P2MapEffect.IntermissionIceHide), Is.EqualTo(hers + 67.16f).Within(0.05f));
        });
    }

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static bool IsTimeline(Dictionary<string, string> row) => row["kind"] == "ac" && row["id"] == "0x197";

    private static float StatusAt(IEnumerable<Dictionary<string, string>> rows, string kind, string actor, ushort status)
        => rows.Where(r => r["kind"] == kind && r["actor"] == actor && r["id"] == $"{status}").Select(At).Single();

    private static (IReadOnlyList<Dictionary<string, string>> Rows, string Usurper, string Veil) Intermission()
    {
        IReadOnlyList<Dictionary<string, string>>? rows = null;
        string? usurper = null;
        string? veil = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Overrides = o => ((FruP2UsurperStateOverrides)o).StartFrom = FruP2UsurperPart.Intermission,
            Probe = p =>
            {
                rows ??= p.Fake.Timeline.Rows;
                foreach (var enemy in p.World.Children.OfType<SimEnemy>())
                {
                    if (enemy.BNpcBaseId == BNpcBaseId.UsurperP2) usurper ??= enemy.EntityId.ToString("X8");
                    if (enemy.BNpcBaseId == P2BNpcBaseId.IceVeil) veil ??= enemy.EntityId.ToString("X8");
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        return (rows!, usurper!, veil!);
    }

    // A later start finds her in her form, which comes in her spawn: the client has her only some frames after it, as
    // in game, and drops what is sent to her before.
    [TestCase(FruP2UsurperPart.DiamondDust, false)]
    [TestCase(FruP2UsurperPart.MirrorMirror, true)]
    public void ALaterStartBringsHerFormInHerSpawn(FruP2UsurperPart part, bool light)
    {
        var rows = new List<Dictionary<string, string>>();
        string? usurper = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 1f,
            Overrides = o =>
            {
                ((FruP2UsurperStateOverrides)o).StartFrom = part;
                ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (2, 6);
            },
            Probe = p =>
            {
                if (!p.Crossed(0.9f)) return;
                usurper = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.UsurperP2).EntityId.ToString("X8");
                rows.AddRange(p.Fake.Timeline.Rows);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var hers = rows.Where(r => r["actor"] == usurper).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(hers.Single(r => r["kind"] == "spawn")["detail"], Does.Contain("model_state=0x4"));
            Assert.That(hers.Count(r => r["kind"] == "status_gain" && r["id"] == TransfigurationStatus.ToString()
                                        && r["detail"].Contains("on_spawn")), Is.EqualTo(light ? 1 : 0));
        });
    }
}
