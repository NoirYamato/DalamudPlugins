using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Quickmarch: he lines up north, (0, -22), Nael east of him and Twintania west; twisters under the
// main tank, the shield healer, the second melee and the caster; Megaflare's markers on both melee and the physical
// ranged, its bursts on both healers, the first melee and the physical ranged, its stack on the second melee; the shakers
// on both healers and the caster; the tethers on the first melee and the caster.
// Blackfire: Nael north, (0, -24), Twintania east and he south-west; the dive on the physical ranged; Megaflare's markers
// on the main tank, the regen healer, the first melee and the physical ranged, the stack on the first melee, so the off
// tank (45), the shield healer (135), the second melee (225) and the caster (315) take the towers; the Hypernovas on the
// off tank, the shield healer, the second melee and the caster in turn; the Beam on the second melee.
// Fellruin: he by neurolink A, Nael by B and Twintania by C; Raven Dive first, on the physical ranged; the tethers on the
// regen healer and the caster; the Meteor Streams on the main tank, the regen healer, the first melee and the caster.
// Heavensfall: he north-west, Nael north and Twintania north-east; his dive on the first melee and hers on the physical
// ranged; twisters under the main tank, the regen healer, the second melee and the caster; Megaflare's puddles under the
// off tank, the shield healer, the first melee and the physical ranged; towers on slots 0, 1, 4, 5, 9, 10, 12 and 13, so
// the off tank takes north (0), the shield healer 22.5, the second melee east, the caster 112.5, the physical ranged
// 202.5, the first melee 225, the regen healer west and the main tank 292.5; the cones turn clockwise; the Hypernovas on
// the main tank, the second melee and the caster in turn; the Fireball on the shield healer.
// Tenstrike: the hatches on the regen healer (neurolink A), the second melee (B) and the physical ranged (C); the Meteor
// Streams on the first melee, the second melee, the physical ranged, the caster, the regen healer, the shield healer, the
// main tank and the off tank in turn; the first Earth Shakers on the main tank, the shield healer, the first melee and the
// caster.
// Grand Octet: Nael north, he north-east, Twintania south, Firehorn east, Iceclaw south-east, Thunderwing south-west, the
// Tail of Darkness west and the Fang of Light north-west, so the dragons dive clockwise from him; Nael's dive on the main
// tank, the dragons' on the off tank, the regen healer, the shield healer, the first melee and the second melee in turn,
// his on the caster and hers on the physical ranged; towers north-east, south-east, south-west and north-west; Megaflare's
// markers on the main tank, the regen healer, the first melee and the caster, its stack on the first melee; twisters
// under the off tank, the shield healer, the second melee and the physical ranged; the main tank's limit break 3 on.
public class UcobP3BahamutPrimeScenarioTests
{
    private static void Pin(UcobP3BahamutPrimeStateOverrides o)
    {
        o.QuickmarchSpot = UcobP3Compass.N;
        o.QuickmarchTwistersPin = [MainTank, ShieldHealer, MeleeDpsB, CasterDps];
        o.QuickmarchMarkedPin = [MeleeDpsA, MeleeDpsB, PhysRangedDps];
        o.QuickmarchSpreadsPin = [RegenHealer, ShieldHealer, MeleeDpsA, PhysRangedDps];
        o.QuickmarchStackOnPin = MeleeDpsB;
        o.QuickmarchTethersPin = [MeleeDpsA, CasterDps];
        o.BlackfireNaelSpot = UcobP3Compass.N;
        o.BlackfireDivePin = PhysRangedDps;
        o.BlackfireMarkedPin = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];
        o.BlackfireStackOnPin = MeleeDpsA;
        o.BlackfireHypernovasPin = [OffTank, ShieldHealer, MeleeDpsB, CasterDps];
        o.BlackfireBeamPin = MeleeDpsB;
        o.FellruinLinksPin = [UcobP3Boss.Bahamut, UcobP3Boss.Nael, UcobP3Boss.Twintania];
        o.FellruinQuote = UcobP3FellruinQuote.RavenDiveFirst;
        o.FellruinRavenDivePin = PhysRangedDps;
        o.FellruinTethersPin = [RegenHealer, CasterDps];
        o.FellruinMeteorsPin = [MainTank, RegenHealer, MeleeDpsA, CasterDps];
        o.HeavensfallNaelSpot = UcobP3Compass.N;
        o.HeavensfallOrderPin = [UcobP3Boss.Bahamut, UcobP3Boss.Nael, UcobP3Boss.Twintania];
        o.HeavensfallDivesPin = [MeleeDpsA, PhysRangedDps];
        o.HeavensfallTwistersPin = [MainTank, RegenHealer, MeleeDpsB, CasterDps];
        o.HeavensfallPuddlesPin = [OffTank, ShieldHealer, MeleeDpsA, PhysRangedDps];
        o.HeavensfallTowersPin = [0, 1, 4, 5, 9, 10, 12, 13];
        o.HeavensfallTurn = UcobP3Turn.Clockwise;
        o.HeavensfallHypernovasPin = [MainTank, MeleeDpsB, CasterDps];
        o.HeavensfallFireballPin = ShieldHealer;
        o.TenstrikeHatchesPin = [RegenHealer, MeleeDpsB, PhysRangedDps];
        o.TenstrikeMeteorsPin = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer, MainTank, OffTank];
        o.TenstrikeShakersPin = [MainTank, ShieldHealer, MeleeDpsA, CasterDps];
        o.OctetRimPin =
        [
            UcobP3Flier.Nael, UcobP3Flier.Bahamut, UcobP3Flier.Firehorn, UcobP3Flier.Iceclaw,
            UcobP3Flier.Twintania, UcobP3Flier.Thunderwing, UcobP3Flier.TailOfDarkness, UcobP3Flier.FangOfLight,
        ];
        o.OctetDivesPin = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps, PhysRangedDps];
        o.OctetTowersPin = [UcobP3Compass.NE, UcobP3Compass.SE, UcobP3Compass.SW, UcobP3Compass.NW];
        o.OctetMarkedPin = [MainTank, RegenHealer, MeleeDpsA, CasterDps];
        o.OctetStackOnPin = MeleeDpsA;
        o.OctetTwistersPin = [OffTank, ShieldHealer, MeleeDpsB, PhysRangedDps];
        o.OctetTankLimitBreak3 = true;
    }

    private static NegativeRun<UcobP3BahamutPrimeScenario> Prime(PartyRole player, Action<UcobP3BahamutPrimeStateOverrides>? set = null)
        => Negative<UcobP3BahamutPrimeScenario>(player)
            .Overrides<UcobP3BahamutPrimeStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static UcobP3BahamutPrimeState State(ScenarioProbe p) => ((UcobP3BahamutPrimeScenario)p.Game.ActiveScenario!).State!;

    private static void Stand(ScenarioProbe p, PartyRole role, Vector3 at)
    {
        var member = p.Member(role)!;
        member.StopMoving();
        member.SetPosition(new Placement(at with { Y = 0f }, member.Rotation));
    }

    // ---- The transition

    // Ten yalms out from the middle as Seventh Umbral Era throws the party 11 y further.
    [Test]
    public void SeventhUmbralEraThrowsWhoeverStandsTooFarOutIntoTheWall()
        => Prime(MeleeDpsA)
            .TeleportAt(T - 1f, to: new(0f, 13f))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    // A human the check reads, behind him with the party, the gauge emptied so the main tank has nothing to press.
    [Test]
    public void CalamitousBlazeKillsAHumanNoLimitBreakCovers()
        => Prime(RegenHealer)
            .WithMitigationChecks()
            .At(T - 3f, p => p.World.Party.LimitBreak.Set(0))
            .TeleportAt(T + 5f, to: BehindHim)
            .ShouldKill(ActionId.CalamitousBlaze, RegenHealer);

    [Test]
    public void TheMainTanksLimitBreak3CarriesAHumanThroughCalamitousBlaze()
    {
        var covered = false;
        var run = Run(RegenHealer, stopAt: T + 10f, mitigationChecks: true,
                      probe: p => { if (p.Crossed(CalamitousBlazeAt + 0.5f)) covered = TankPresses.LimitBreak3Up(p.World.Party.Get(RegenHealer)!); },
                      takeovers: [new Takeover(T + 5f, BehindHim)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(covered, Is.True, "the main tank's limit break 3 on the regen healer as Calamitous Blaze lands");
    }

    // ---- Between the trios

    // Beside the main tank, inside his breath.
    [Test]
    public void FlareBreathKillsANonTankInFrontOfHim()
        => Prime(MeleeDpsA)
            .TeleportAt(FlareBreathsAt[0] - 1f, to: new(7f, 1.5f))
            .ShouldKill(ActionId.FlareBreath, MeleeDpsA);

    // ---- Quickmarch

    [Test]
    public void MegaflareDiveCatchesWhoeverStaysInItsLine()
        => Prime(CasterDps)
            .TeleportAt(QuickmarchDiveBarsAt + 1f, to: new(0f, 5f))
            .ShouldKill(ActionId.MegaflareDive, CasterDps);

    [Test]
    public void LunarDiveCatchesWhoeverStaysInItsLine()
        => Prime(CasterDps)
            .TeleportAt(QuickmarchDiveBarsAt + 1f, to: new(10f, 5f))
            .ShouldKill(ActionId.LunarDive, CasterDps);

    [Test]
    public void StayingOnYourTwisterSetsItOff()
        => Prime(ShieldHealer)
            .FreezeAt(QuickmarchTwistersAt - 0.5f)
            .ShouldKill(ActionId.TwisterSetOff, ShieldHealer);

    // The caster, marked for nothing, stands on the first melee as its burst goes off.
    [Test]
    public void AMegaflareBurstKillsAnyoneElseInIt()
        => Prime(CasterDps)
            .FreezeAt(QuickmarchSpreadsAt - 0.6f)
            .At(QuickmarchSpreadsAt - 0.4f, p => Stand(p, CasterDps, p.Member(MeleeDpsA)!.Position))
            .ShouldKill(ActionId.MegaflareSpread, CasterDps);

    [Test]
    public void AMegaflarePuddleLandsWhereItsPlayerStood()
        => Prime(RegenHealer)
            .FreezeAt(QuickmarchPuddleBarsAt - 0.2f)
            .ShouldKill(ActionId.MegaflarePuddle, RegenHealer);

    [Test]
    public void MegaflaresStackTakenAloneKillsItsPlayer()
        => Prime(MeleeDpsB)
            .TeleportAt(QuickmarchStackAt - 1f, to: new(12f, 12f))
            .ShouldKill(ActionId.MegaflareStack, MeleeDpsB);

    // The regen healer stands on the shield healer: both are in both cones.
    [Test]
    public void TwoEarthShakersOnOnePlayerKillIt()
        => Prime(RegenHealer)
            .FreezeAt(QuickmarchShakersAt - 1.2f)
            .At(QuickmarchShakersAt - 1f, p => Stand(p, RegenHealer, p.Member(ShieldHealer)!.Position))
            .ShouldKill(ActionId.EarthShakerCone, RegenHealer, ShieldHealer);

    // The main tank stands still from the tethers on: the off tank takes one, and the other stays on its non-tank.
    [Test]
    public void TempestWingKillsANonTankStillHoldingItsTether()
        => Prime(MainTank)
            .FreezeAt(QuickmarchTethersAt + 0.1f)
            .ShouldKillSomeone(ActionId.TempestWing);

    [Test]
    public void TempestWingsBlastKillsWhoeverStandsByItsHolder()
        => Prime(PhysRangedDps)
            .FreezeAt(QuickmarchTempestWingAt)
            .At(QuickmarchTempestWingAt + 0.2f, p => Stand(p, PhysRangedDps, p.Member(OffTank)!.Position))
            .ShouldKill(ActionId.TempestWingBlast, PhysRangedDps);

    // ---- Blackfire

    // The physical ranged stands off to one side as its marker comes and is back with the party by the bar: he faces
    // the spot it left.
    [Test]
    public void MegaflareDiveAimsWhereItsPlayerStoodAsItsMarkerCame()
    {
        var aside = new Vector3(10f, 0f, 8f);
        float? facing = null, toAside = null;
        var run = Run(CasterDps, stopAt: BlackfireDiveBarAt + 0.5f, probe: p =>
        {
            if (p.Crossed(BlackfireDiveMarkerAt - 0.1f)) Stand(p, PhysRangedDps, aside);
            if (p.Crossed(BlackfireDiveMarkerAt + 0.05f)) Stand(p, PhysRangedDps, Vector3.Zero);
            if (!p.Crossed(BlackfireDiveBarAt + 0.2f) || State(p).Bahamut is not { } him) return;
            facing = BearingOf(him.Rotation);
            toAside = MathF.Atan2(aside.X - him.Position.X, -(aside.Z - him.Position.Z)) * 180f / MathF.PI;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(facing, Is.Not.Null);
        Assert.That(Math.Abs(((facing!.Value - toAside!.Value) % 360f + 540f) % 360f - 180f), Is.LessThan(1f), $"he faces {facing}, the spot is at {toAside}");
    }

    // The first Liquid Hell fell on the party in the middle; the first melee is put back in it once the Beam is shared.
    [Test]
    public void LiquidHellsPuddleBurnsWhoeverStandsInIt()
        => Prime(MeleeDpsA)
            .TeleportAt(BlackfireBeamAt + 0.8f, to: new(0f, 0.5f))
            .ShouldDieOfStatus(StatusId.Burns, MeleeDpsA);

    [Test]
    public void OneShortOfTheThermionicBeamKillsTheRest()
        => Prime(CasterDps)
            .TeleportAt(BlackfireBeamAt - 1f, to: new(15f, 0f))
            .ShouldKill(ActionId.ThermionicBeam, AllBut(CasterDps));

    // The shield healer never walks to its tower, the Hypernovas left to others so none lands on it.
    [Test]
    public void AnEmptyTowerBringsMegaflareStrike()
        => Prime(ShieldHealer, o => o.BlackfireHypernovasPin = [MeleeDpsA, PhysRangedDps, MeleeDpsB, CasterDps])
            .FreezeAt(BlackfireMarkersAt)
            .ShouldKill(ActionId.MegaflareStrike, PerRole.All.ToArray());

    [Test]
    public void MegaflaresStackTakenAloneKillsItsPlayerInBlackfireToo()
        => Prime(MeleeDpsA)
            .TeleportAt(BlackfireStackAt - 1f, to: new(0f, 16f))
            .ShouldKill(ActionId.MegaflareStack, MeleeDpsA);

    // The off tank stands still beside its tower as the first Hypernova lands on it.
    [Test]
    public void AHypernovasPuddleBleedsWhoeverStaysInIt()
        => Prime(OffTank)
            .FreezeAt(BlackfireHypernovasAt[0] - 0.5f)
            .ShouldDieOfStatus(StatusId.Bleeding, OffTank);

    // ---- Fellruin

    [Test]
    public void AethericProfusionKillsWhoeverStandsOutsideANeurolink()
        => Prime(CasterDps)
            .TeleportAt(FellruinProfusionAt + 2f, to: new(0f, 0f))
            .ShouldKill(ActionId.AethericProfusion, CasterDps);

    [Test]
    public void RavenDiveKillsWhoeverSharesIt()
        => Prime(MeleeDpsB)
            .FreezeAt(FellruinMovesAt[0] - 0.6f)
            .At(FellruinMovesAt[0] - 0.3f, p => Stand(p, MeleeDpsB, p.Member(PhysRangedDps)!.Position))
            .ShouldKill(ActionId.RavenDive, MeleeDpsB);

    // Seven yalms off Nael, to her side as seen from the middle, wherever Raven Dive took her.
    [Test]
    public void LunarDynamoCatchesWhoeverStandsAwayFromHer()
        => Prime(MeleeDpsA)
            .FreezeAt(FellruinMovesAt[1] - 0.8f)
            .At(FellruinMovesAt[1] - 0.6f, p =>
            {
                var her = State(p).Nael!.Position with { Y = 0f };
                var outward = Vector3.Normalize(her);
                Stand(p, MeleeDpsA, her + 7f * new Vector3(-outward.Z, 0f, outward.X));
            })
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    [Test]
    public void AMeteorStreamKillsAnyoneElseInIt()
        => Prime(MeleeDpsB)
            .FreezeAt(FellruinMeteorsAt[0] - 0.4f)
            .At(FellruinMeteorsAt[0] - 0.2f, p => Stand(p, MeleeDpsB, p.Member(MeleeDpsA)!.Position))
            .ShouldKill(ActionId.MeteorStream, MeleeDpsB);

    // ---- Heavensfall

    // Ten yalms north of the middle as her marker comes: her line from the north-east runs through it, his through the
    // party in the middle misses it.
    [Test]
    public void TwintaniasDiveCatchesWhoeverStaysInItsLine()
        => Prime(PhysRangedDps)
            .TeleportAt(HeavensfallMarkersAt - 0.5f, to: new(0f, -10f))
            .ShouldKill(ActionId.TwistingDive, PhysRangedDps);

    [Test]
    public void StayingOnYourTwisterSetsItOffInHeavensfall()
        => Prime(MainTank)
            .FreezeAt(HeavensfallTwistersAt - 0.5f)
            .ShouldKill(ActionId.TwisterSetOff, MainTank);

    // Fifteen yalms out as Ragnarok throws the party 10 y further.
    [Test]
    public void HeavensfallThrowsWhoeverStandsTooFarOutIntoTheWall()
        => Prime(MeleeDpsB)
            .TeleportAt(HeavensfallKnockbackAt - 0.5f, to: new(15f, 0f))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    // The off tank leaves its tower under Nael for the middle once the knockback has thrown it there.
    [Test]
    public void AnEmptyTowerBringsMegaflareStrikeInHeavensfall()
        => Prime(OffTank)
            .TeleportAt(HeavensfallTowerBarsAt + 7f, to: new(0f, 0f))
            .ShouldKill(ActionId.MegaflareStrike, PerRole.All.ToArray());

    // Ten yalms east as the first pair, square to Nael, goes out.
    [Test]
    public void AThermionicBurstConeKillsWhoeverStandsInIt()
        => Prime(CasterDps)
            .TeleportAt(ThermionicBurstBarsAt[0] + 1f, to: new(10f, 0f))
            .ShouldKill(ActionId.ThermionicBurst, CasterDps);

    // The Fireball's player takes it alone, far from the party.
    [Test]
    public void HeavensfallsFireballTakenAloneKillsItsPlayer()
        => Prime(ShieldHealer)
            .TeleportAt(HeavensfallFireballAt - 1f, to: new(0f, 18f))
            .ShouldKill(ActionId.Fireball, ShieldHealer);

    // ---- Tenstrike

    // The regen healer's oviform finds it 6 y north of the middle, between neurolinks A and B.
    [Test]
    public void AnOviformSetOffOutsideANeurolinkWipesTheParty()
        => Prime(RegenHealer)
            .TeleportAt(TenstrikeGeneratesAt[0] + 1f, to: new(0f, -6f))
            .ShouldKill(ActionId.DeepHatch, PerRole.All.ToArray());

    // Four yalms west of neurolink A as the regen healer's hatch goes off in it.
    [Test]
    public void ABystanderCaughtByAHatchDies()
        => Prime(CasterDps)
            .TeleportAt(TenstrikeGeneratesAt[0] + 2f, to: Link(WaymarkSlot.A) + new Vector2(-4f, 0f))
            .ShouldKill(ActionId.Hatch, CasterDps)
            .ShouldKillNoOneElse();

    // The regen healer goes back into neurolink A once its Meteor Stream has landed, still under its first hatch's Mana
    // Hypersensitivity, as the second oviform comes.
    [Test]
    public void ASecondHatchKillsItsPlayerStillUnderTheFirst()
        => Prime(RegenHealer)
            .TeleportAt(TenstrikeMeteorsAt[4] + 0.7f, to: Link(WaymarkSlot.A))
            .ShouldKill(ActionId.Hatch, RegenHealer);

    [Test]
    public void AMeteorStreamKillsAnyoneElseInItInTenstrike()
        => Prime(MeleeDpsB)
            .FreezeAt(TenstrikeMeteorsAt[0] - 0.4f)
            .At(TenstrikeMeteorsAt[0] - 0.2f, p => Stand(p, MeleeDpsB, p.Member(MeleeDpsA)!.Position))
            .ShouldKill(ActionId.MeteorStream, MeleeDpsB);

    // The shield healer stands on the main tank: both are in both cones.
    [Test]
    public void TwoEarthShakersOnOnePlayerKillItInTenstrike()
        => Prime(ShieldHealer)
            .FreezeAt(TenstrikeShakersAt[0] - 1.2f)
            .At(TenstrikeShakersAt[0] - 1f, p => Stand(p, ShieldHealer, p.Member(MainTank)!.Position))
            .ShouldKill(ActionId.EarthShakerCone, ShieldHealer, MainTank);

    // The main tank, a first shaker, stays in the second set's cone on the regen healer beside it.
    [Test]
    public void AnEarthShakerKillsWhoeverTheFirstSetLeftUnderItsDebuff()
        => Prime(MainTank)
            .FreezeAt(TenstrikeShakersAt[1] - 1.2f)
            .At(TenstrikeShakersAt[1] - 1f, p => Stand(p, MainTank, p.Member(RegenHealer)!.Position))
            .ShouldKill(ActionId.EarthShakerCone, MainTank);

    // ---- Grand Octet

    // The caster stands where the main tank stood as Nael's marker came: her line runs through it.
    [Test]
    public void NaelsDiveAimsWhereItsPlayerStoodAsItsMarkerCame()
        => Prime(CasterDps)
            .FreezeAt(OctetNaelMarkerAt - 0.5f)
            .At(OctetNaelMarkerAt - 0.1f, p => Stand(p, CasterDps, p.Member(MainTank)!.Position))
            .ShouldKill(ActionId.LunarDive, CasterDps);

    // The caster stands on the off tank as Firehorn, the first dragon, turns to it.
    [Test]
    public void ADragonsDiveKillsAnyoneButItsPlayerInItsLine()
        => Prime(CasterDps)
            .FreezeAt(CauterizeBarsAt[0] - 0.8f)
            .At(CauterizeBarsAt[0] - 0.6f, p => Stand(p, CasterDps, p.Member(OffTank)!.Position))
            .ShouldKill(ActionId.CauterizeFirst + (uint)UcobDragon.Firehorn, CasterDps);

    // The physical ranged stays where it baited her.
    [Test]
    public void TwintaniasOctetDiveCatchesItsPlayerStayingInItsLine()
        => Prime(PhysRangedDps)
            .FreezeAt(OctetTwintaniaBarAt - 0.3f)
            .ShouldKill(ActionId.TwistingDive, PhysRangedDps);

    // A human the check reads shares the stack beside the first melee, the gauge emptied so the main tank has nothing
    // to press.
    [Test]
    public void TheOctetsMegaflareStackKillsAHumanNoLimitBreakCovers()
        => Prime(MeleeDpsB)
            .WithMitigationChecks()
            .At(GO + 1f, p => p.World.Party.LimitBreak.Set(0))
            .FreezeAt(OctetStackAt - 1f)
            .ShouldKill(ActionId.MegaflareStack, MeleeDpsB);

    [Test]
    public void TheMainTanksLimitBreak3CarriesAHumanThroughTheOctetsStack()
    {
        var covered = false;
        var run = Run(MeleeDpsB, stopAt: OctetStackAt + 1.5f, mitigationChecks: true,
                      probe: p => { if (p.Crossed(OctetStackAt + 0.5f)) covered = TankPresses.LimitBreak3Up(p.World.Party.Get(MeleeDpsB)!); },
                      takeovers: [new Takeover(OctetStackAt - 1f, null)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(covered, Is.True, "the main tank's limit break 3 on the second melee as the stack lands");
    }

    // With the limit break off in the settings nobody presses it, and the stack is shared without it.
    [Test]
    public void WithTheLimitBreakOffTheStackIsSharedWithoutIt()
    {
        var pressed = false;
        var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            WriteArtifactsOnFailure = false,
            StopAt = OctetStackAt + 1.5f,
            Probe = p => { if (p.Crossed(OctetStackAt + 0.5f)) pressed = TankPresses.LimitBreak3Up(p.World.Party.Get(MeleeDpsA)!); },
            Overrides = o =>
            {
                Pin((UcobP3BahamutPrimeStateOverrides)o);
                ((UcobP3BahamutPrimeStateOverrides)o).OctetTankLimitBreak3 = false;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(pressed, Is.False, "no limit break 3 as the stack lands");
    }

    // Seeds whose Blackfire puddles once left bots standing: turning every frame from one way out of two Hypernovas to the
    // other, until dead (the first) or adrift (the next three); at a puddle with both ways round as long, half the party in
    // the fifth and the off tank in the sixth; and at a gap the map let paths into and the steering did not (the last three).
    [TestCase(2017762471, PhysRangedDps, UcobP3BahamutPrimePart.SeventhUmbralEra)]
    [TestCase(1000, MainTank, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(1028, MeleeDpsA, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(2001014, PhysRangedDps, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(1001257, OffTank, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(4001201, OffTank, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(1006, PhysRangedDps, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(2001071, CasterDps, UcobP3BahamutPrimePart.Blackfire)]
    [TestCase(3001105, OffTank, UcobP3BahamutPrimePart.Blackfire)]
    public void BotsAmongBlackfiresPuddlesKeepWalking(int seed, PartyRole player, UcobP3BahamutPrimePart part)
    {
        const int turnsRoundAtMost = 5;
        const float standsAtMost = 1f;
        const float withFarToGo = 1.5f;
        const float standsWithin = 0.75f;
        var startsAt = UcobP3BahamutPrimeParts.FightClock(part);
        var turns = PerRole.All.ToDictionary(role => role, _ => 0);
        var stood = PerRole.All.ToDictionary(role => role, _ => 0f);
        var heading = new Dictionary<PartyRole, Vector2>();
        var stands = new Dictionary<PartyRole, (Vector2 At, float Since)>();
        var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            StopAt = B + 33f - startsAt,
            Overrides = o => ((UcobP3BahamutPrimeStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                if (p.Time + startsAt < BlackfireTowerBarsAt + 8f) return;
                foreach (var role in PerRole.All)
                {
                    if (p.Member(role) is not { } member) continue;
                    var at = new Vector2(member.Position.X, member.Position.Z);
                    var walks = member.MoveDestination is { } to ? new Vector2(to.X, to.Z) - at : Vector2.Zero;
                    if (heading.TryGetValue(role, out var before) && Vector2.Dot(before, walks) < 0f) turns[role]++;
                    heading[role] = walks;
                    if (walks.Length() < withFarToGo || !stands.TryGetValue(role, out var since) || Vector2.Distance(since.At, at) > standsWithin)
                        stands[role] = (at, p.Time);
                    else stood[role] = MathF.Max(stood[role], p.Time - since.Since);
                }
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                Assert.That(turns[role], Is.LessThanOrEqualTo(turnsRoundAtMost), $"{role}'s turns round");
                Assert.That(stood[role], Is.LessThanOrEqualTo(standsAtMost), $"seconds {role} stood with far to go");
            }
        });
    }

    // Seeds that leave a bot outside two Hypernova puddles with a gap between them its steering won't enter, two ways round as
    // near. It has to walk one of them, not turn between them on the spot.
    [TestCase(70166299, MeleeDpsB)]
    [TestCase(70704791, PhysRangedDps)]
    [TestCase(70799819, MeleeDpsA)]
    [TestCase(71330392, MeleeDpsA)]
    public void BotsAmongTheConesKeepWalking(int seed, PartyRole player)
    {
        const int turnsRoundAtMost = 8;
        var stood = new Dictionary<PartyRole, Vector2>();
        var heading = new Dictionary<PartyRole, Vector2>();
        var turns = PerRole.All.ToDictionary(role => role, _ => 0);
        var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            StopAt = 35f,
            Overrides = o => ((UcobP3BahamutPrimeStateOverrides)o).StartFrom = UcobP3BahamutPrimePart.Heavensfall,
            Probe = p =>
            {
                foreach (var role in PerRole.All)
                {
                    if (p.Member(role) is not { } member) continue;
                    var at = new Vector2(member.Position.X, member.Position.Z);
                    var walked = stood.TryGetValue(role, out var before) ? at - before : Vector2.Zero;
                    stood[role] = at;
                    if (walked.Length() < 0.005f) continue;
                    if (heading.TryGetValue(role, out var last) && Vector2.Dot(last, walked) < 0f) turns[role]++;
                    heading[role] = walked;
                }
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All) Assert.That(turns[role], Is.LessThanOrEqualTo(turnsRoundAtMost), $"{role}'s turns round");
        });
    }

    // Three puddles down and a fourth landing on the party, set by hand once Blackfire's own are gone. The nearest clear spot
    // lies past a gap between two of them that the bots' steering won't enter.
    [Test]
    public void BotsLeaveAPuddleByAWayNoOtherBars()
    {
        const float landsAt = F - 1.5f;
        Vector3[] down = [new(-0.11f, 0f, -2.40f), new(7.67f, 0f, 0.70f), new(-5.35f, 0f, 6.99f)];
        Vector3 lands = new(-0.71f, 0f, 5.48f);
        var startsAt = UcobP3BahamutPrimeParts.FightClock(UcobP3BahamutPrimePart.Fellruin);
        var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = landsAt + 5f - startsAt,
            Overrides = o => ((UcobP3BahamutPrimeStateOverrides)o).StartFrom = UcobP3BahamutPrimePart.Fellruin,
            Probe = p =>
            {
                if (!p.Crossed(landsAt - startsAt)) return;
                ThreeDownAndOneLanding(p, down, lands, landsAt);
                foreach (var role in PerRole.All) Stand(p, role, new(-0.37f, 0f, 3.69f));
            },
        });

        Assert.That(run.Passed, run.ToString);
    }

    // Three puddles down and a fourth landing on two bots on their way round them: back lies a pocket at the wall, on the way
    // to the others.
    [Test]
    public void BotsWalkOnRatherThanIntoAPocket()
    {
        const float landsAt = F - 1.5f, theyAreThereBy = landsAt + 5.5f;
        Vector3[] down = [new(8f, 0f, 0f), new(3.9f, 0f, -13.5f), new(9.6f, 0f, -5.8f)];
        Vector3 lands = new(15.4f, 0f, -6.8f);
        var startsAt = UcobP3BahamutPrimeParts.FightClock(UcobP3BahamutPrimePart.Fellruin);
        Dictionary<PartyRole, float> fromHim = [];
        var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = theyAreThereBy + 0.1f - startsAt,
            Overrides = o => ((UcobP3BahamutPrimeStateOverrides)o).StartFrom = UcobP3BahamutPrimePart.Fellruin,
            Probe = p =>
            {
                if (p.Crossed(theyAreThereBy - startsAt))
                    foreach (var role in new[] { OffTank, ShieldHealer }) fromHim[role] = p.Member(role)!.Position.Length();
                if (!p.Crossed(landsAt - startsAt)) return;
                ThreeDownAndOneLanding(p, down, lands, landsAt);
                Stand(p, OffTank, new(15.3f, 0f, -7.1f));
                Stand(p, ShieldHealer, new(15.1f, 0f, -8.0f));
            },
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(fromHim[OffTank], Is.LessThan(9f));
            Assert.That(fromHim[ShieldHealer], Is.LessThan(9f));
        });
    }

    private static void ThreeDownAndOneLanding(ScenarioProbe p, Vector3[] down, Vector3 lands, float landsAt)
    {
        var state = State(p);
        foreach (var at in down)
        {
            state.HypernovaAims.Add((at, landsAt - HypernovaPuddleAfter));
            state.Hypernovas.Show(p.World, at);
        }
        state.HypernovaAims.Add((lands, landsAt));
        p.World.Events.Add(HypernovaPuddleAfter, () => state.Hypernovas.Show(p.World, lands));
    }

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
            var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Passed, $"seed {seed}: {run}");
            Assert.That(run.Elapsed, Is.GreaterThan(OctetEndsAt - 0.1f), $"seed {seed}: {run}");
        }
    }

    // Rooted by its own limit break 3 from before Twintania's marker until her dive has gone, he baits her from where he
    // presses it, so he presses it only where her line misses every tower.
    [Test]
    public void AMainTankWhoBaitsTwintaniaAndPressesTheLimitBreakKeepsHerLineOffTheTowers()
    {
        Assert.Multiple(() =>
        {
            for (var i = 0; i < 40; i++)
            {
                var seed = Random.Shared.Next();
                var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, seed, new ScenarioRunOptions
                {
                    PlayerRole = MeleeDpsB,
                    WriteArtifactsOnFailure = false,
                    Overrides = o =>
                    {
                        var overrides = (UcobP3BahamutPrimeStateOverrides)o;
                        overrides.StartFrom = UcobP3BahamutPrimePart.GrandOctet;
                        overrides.OctetDivesPin = [OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, MainTank];
                    },
                });
                Assert.That(run.Passed, $"seed {seed}: {run}");
            }
        });
    }

    [Test]
    public void ThePinnedRollsPlayOutWithTheBots()
    {
        var run = Run(CasterDps);
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(OctetEndsAt - 0.1f), run.ToString);
    }

    // His logged swings, each part counted from its own start: from the moment he turns targetable after the
    // transition, Flatten's bar holding one back; Quickmarch's three and the one Flatten held into Blackfire; Blackfire's
    // first, at once on the off tank in its tower; Fellruin's, as its Gigaflare lands and across its Flatten;
    // Heavensfall's, as he turns targetable and after its Gigaflare; and Tenstrike's, its Gigaflare and its Flatten
    // holding them back. None comes in Grand Octet.
    private static readonly (float From, float[] Swings)[] LoggedSwings =
    [
        (T, [11.04f, 14.08f, 17.11f, 20.14f, 27.20f]),
        (Q, [26.77f, 29.80f, 32.82f]),
        (B, [-1.24f, 22.62f]),
        (F, [28.56f, 31.59f, 34.62f, 37.65f, 44.69f, 47.71f, 50.74f]),
        (H, [33.62f, 42.66f, 45.68f, 48.70f, 51.72f, 54.75f, 57.78f]),
        (TS, [32.49f, 41.54f, 44.56f, 51.58f]),
    ];

    [Test]
    public void HeSwingsHisAutoAttacksWhenThePullsShowThem()
    {
        SimTimeline? timeline = null;
        var run = Run(CasterDps, probe: p => timeline ??= p.Fake.Timeline);
        Assert.That(run.Passed, run.ToString);
        var swings = timeline!.Rows
            .Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.AutoAttack}")
            .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
            .Order()
            .ToArray();
        foreach (var (from, logged) in LoggedSwings)
            foreach (var at in logged.Select(t => from + t))
                Assert.That(swings.Any(t => Math.Abs(t - at) <= 0.1f), $"a swing at {at:0.00} s; his swings: {string.Join(", ", swings.Select(t => t.ToString("0.00", CultureInfo.InvariantCulture)))}");
        Assert.That(swings.Zip(swings.Skip(1), (a, b) => b - a), Has.All.GreaterThanOrEqualTo(3.0f));
        foreach (var (start, resume) in new[] { (Q, SwingsResumeAt[1]), (B, SwingsResumeAt[2]), (F, SwingsResumeAt[3]), (H, SwingsResumeAt[4]), (TS, SwingsResumeAt[5]) })
            Assert.That(swings.Where(t => t > start + 0.1f && t < resume - 0.1f), Is.Empty, $"between {start} and {resume}");
        Assert.That(swings.Where(t => t > GO + 0.1f), Is.Empty, "in Grand Octet");
    }

    private static readonly Vector2 BehindHim = new(-5f, 0.7f);

    private static Vector2 Link(WaymarkSlot slot)
    {
        var at = LinkSpot(slot);
        return new Vector2(at.X, at.Z);
    }

    private static ScenarioRun Run(PartyRole player, float? stopAt = null, bool mitigationChecks = false, Action<ScenarioProbe>? probe = null,
        Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            Probe = probe,
            Overrides = o => Pin((UcobP3BahamutPrimeStateOverrides)o),
            UserActionsEnabled = mitigationChecks,
            Takeovers = takeovers ?? [],
        });
}
