using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;
using Fight = AnoMech.Scenarios.Umad.P4KefkaSaysPhase.UmadP4KefkaSaysPhaseScenario;
using StatusId = AnoMech.Scenarios.Umad.UmadConstants.StatusId;

namespace AnoMech.Tests;

// The mechanics' own rules are UmadP4KefkaSaysScenarioTests'. These pin the same rolls, so the short set's lightning is on
// RH and R and its stacks on SH and C, the long set lies with its lone water on OT and M2, and the wounds are all Black.
//
//  66.65 the Flood from the north, White on the west: MT RH M1 R under Black (4.5,z), OT SH M2 C under White (-4.5,z)
//  75.12 stacks at (0,-10) and (0,10), RH alone at (-10,0) and R at (10,0)   84.24 MT and M1 look away along SW-NE strips
//  91.11 the flames planted in the middle   100.23 the same crosses for the long set   108.14 a lying shriek on RH and R
// 113.82 the spray planted in the middle   119.38 the release, everyone at (3.7,-1.6)
public class UmadP4KefkaSaysPhaseScenarioTests
{
    private const float FacingSouth = 0f;
    private const float FacingNorthEast = 3f * MathF.PI / 4f;

    private static void Pin(UmadP4KefkaSaysPhaseStateOverrides o) => UmadP4KefkaSaysScenarioTests.Pin(o.Pin);

    private static NegativeRun<Fight> KefkaSays(PartyRole player, Action<UmadP4KefkaSaysPhaseStateOverrides>? set = null)
        => Negative<Fight>(player).Overrides<UmadP4KefkaSaysPhaseStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static UmadPlayed Played(Action<UmadP4KefkaSaysPhaseStateOverrides>? set = null, PartyRole? player = null, float? stopAt = null,
        Action<ScenarioProbe>? probe = null)
        => UmadPlayed.Of<Fight, UmadP4KefkaSaysPhaseStateOverrides>(Random.Shared.Next(), set, player, stopAt, probe);

    // ---- what catches a player out of place

    [TestCase(1, 3f, -6f, ActionId.ThrummingThunderIII_Real)]
    [TestCase(2, 4f, 4f, ActionId.BlizzardIIIBlowout_Real)]
    public void StandingInAMysteryMagicDies(int cast, float x, float z, uint spell)
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.MysteryMagicAt[cast] + Fight.MagicLandsAfter - 0.4f, to: new(x, z))
            .ShouldKill(spell, CasterDps);

    [Test]
    public void AnUncleansedBeyondDeathKills()
        => KefkaSays(MainTank)
            .TeleportAt(Fight.FloodLands - 0.5f, to: new(-6f, 1f))
            .ShouldDieOfStatus(StatusId.BeyondDeath, MainTank);

    [Test]
    public void ALostAllaganFieldWipes()
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.FloodLands - 0.5f, to: new(6f, 1f))
            .ShouldKill(ActionId.BlackAntilight, CasterDps)
            .ShouldKill(ActionId.DeathSurge, AllBut(CasterDps));

    [Test]
    public void LeavingAWaterStackKillsTheTwoLeft()
        => KefkaSays(MeleeDpsA)
            .TeleportAt(Fight.ElementsAt[0] - 0.4f, to: Vector2.Zero)
            .ShouldKill(ActionId.DeathWave, MeleeDpsB, CasterDps);

    [Test]
    public void TakingTheLightningIntoTheStackKillsIt()
        => KefkaSays(PhysRangedDps)
            .TeleportAt(Fight.ElementsAt[0] - 0.4f, to: new(0f, 10f))
            .ShouldKill(ActionId.DeathWave, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps);

    [Test]
    public void MovingThroughARealAccelerationBombDies()
        => KefkaSays(MeleeDpsA)
            .FreezeAt(Fight.BombsAt[0] - 0.7f)
            .At(Fight.BombsAt[0] - 0.3f, p => p.HoldMovementInput())
            .ShouldKill(ActionId.DeathBomb, MeleeDpsA);

    [Test]
    public void StandingStillThroughAFakeAccelerationBombDies()
        => KefkaSays(CasterDps)
            .FreezeAt(Fight.BombsAt[0] - 1f)
            .ShouldKill(ActionId.DeathBomb, CasterDps);

    [Test]
    public void LookingAtARealShriekDies()
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.ShrieksAt[0] - 0.4f, to: new(-4.9f, 6.7f), facing: FacingNorthEast)
            .ShouldKill(ActionId.DeathShriek, CasterDps);

    [Test]
    public void LookingAwayFromAFakeShriekDies()
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.ShrieksAt[1] - 0.4f, to: new(0f, 8.2f), facing: FacingSouth)
            .ShouldKill(ActionId.DeathShriek_Lie, CasterDps);

    [TestCase(Fight.ThunderAt + Fight.MagicLandsAfter, 3f, -6f, ActionId.ThrummingThunderIII_Real)]
    [TestCase(Fight.BlizzardAt + Fight.MagicLandsAfter, 4f, 4f, ActionId.BlizzardIIIBlowout_FakeAnim)]
    [TestCase(Fight.ReleaseLands, 4f, 4f, ActionId.BlizzardIIIBlowout_Real)]
    [TestCase(Fight.ReleaseLands, 3f, -6f, ActionId.ThrummingThunderIII_FakeAnim)]
    public void StandingInAStoredSpellOrItsReleaseDies(float lands, float x, float z, uint spell)
        => KefkaSays(CasterDps)
            .TeleportAt(lands - 0.6f, to: new(x, z))
            .ShouldKill(spell, CasterDps);

    [Test]
    public void StayingOnThePlantedFlamesDies()
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.FlamesLand - 0.4f, to: Vector2.Zero)
            .ShouldKill(ActionId.StrayFlames_Chariot, CasterDps);

    [Test]
    public void LeavingThePlantedSprayDies()
        => KefkaSays(CasterDps)
            .TeleportAt(Fight.SprayLands - 0.4f, to: new(-3f, 10f))
            .ShouldKill(ActionId.StraySpray_Donut, CasterDps);

    // ---- Kefka and the ones he calls back

    [Test]
    public void KefkaSwingsAtTheMainTankWhoStaysInReach()
    {
        var swings = Played().Abilities(ActionId.AutoAttack1);

        Assert.Multiple(() =>
        {
            Assert.That(swings.Select(UmadPlayed.Time), Is.EqualTo(Fight.SwingsAt).Within(0.05f));
            Assert.That(swings.Select(row => row["target_name"]).Distinct().Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public void AGrandCrossThatLiesPutsOnItsOwnDebuffs([Values] bool real)
    {
        var played = Played(o => { Pin(o); o.ExdeathCast3Real = real; }, stopAt: 72f);

        Assert.Multiple(() =>
        {
            Assert.That(played.Gains(real ? StatusId.BlackWound : StatusId.BlackWound_Lie), Has.Count.EqualTo(8));
            Assert.That(played.Gains(real ? StatusId.BeyondDeath : StatusId.BeyondDeath_Lie), Has.Count.EqualTo(4));
            Assert.That(played.Gains(StatusId.AllaganField), Has.Count.EqualTo(4));
            Assert.That(played.Abilities(real ? ActionId.DeathSurge : ActionId.DeathSurge_Lie), Has.Count.EqualTo(4));
        });
    }

    // ---- the party's marks and calls

    [Test]
    public void ThePlayersWhoseElementHitsAloneMarkThemselves()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        Played(Pin, MainTank, stopAt: 60f, probe: p =>
        {
            if (!p.Crossed(59f)) return;
            var seats = PerRole.All.ToDictionary(seat => p.Member(seat)!.GameObjectId.ObjectId.ToString("X8"));
            foreach (var row in p.Fake.Timeline.Rows.Where(row => row["kind"] == "ac_target" && row["id"] == "0x1F6" && row["target"] != ""))
                marks[seats[row["target"]]] = (Sign)uint.Parse(row["p"].Split(',')[0][2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        });

        Assert.That(marks, Is.EquivalentTo(new Dictionary<PartyRole, Sign>
        {
            [RegenHealer] = Sign.Bind1, [PhysRangedDps] = Sign.Bind2, [OffTank] = Sign.Ignore1, [MeleeDpsB] = Sign.Ignore2,
        }));
    }

    [TestCase(MainTank, "STILLNESS")]
    [TestCase(CasterDps, "MOTION")]
    [TestCase(ShieldHealer, "MOTION")]
    public void TheBotsCallWhatEachCastWants(PartyRole player, string bomb)
    {
        IReadOnlyList<string> lines = [];
        Played(Pin, player, stopAt: 105f, probe: p => { if (p.Crossed(104f)) lines = [.. p.Chat]; });

        Assert.That(lines, Is.SupersetOf(new[]
        {
            "Gaze1: Look OUT.", "Gaze2: Look INSIDE.", "Fire is AOE (dodge)", "Water is DONUT (stay)", $"Bomb: {bomb}",
            "TRUE lightning (Lines)", "FAKE ice (Cones)",
        }));
    }

    [Test]
    public void WithoutMarksOrCallsThePartySaysNothing()
        => Played(o => { Pin(o); o.Automarkers = Automarkers.Off; o.PartyCalls = false; }, MainTank, stopAt: 60f, probe: p =>
        {
            if (!p.Crossed(59f)) return;
            Assert.That(p.Chat.Where(line => line.Contains("Gaze") || line.Contains("Bomb")), Is.Empty);
            Assert.That(p.Fake.Timeline.Rows.Where(row => row["kind"] == "ac_target" && row["id"] == "0x1F6"), Is.Empty);
        });

    // ---- the rolls

    [Test]
    public void ThePickedDebuffsAreThePlayersInEverySeat([Values] PartyRole player, [Values] UmadP4OwnCrosses crosses, [Values] bool firstShort)
    {
        var own = "";
        var played = Played(o => { o.OwnCrosses = crosses; o.FirstCrossShort = firstShort; }, player, stopAt: 42f,
            probe: p => own = p.Member(player)!.GameObjectId.ObjectId.ToString("X8"));
        var (bombFirst, bombShort, status) = crosses switch
        {
            UmadP4OwnCrosses.ShortBombThenLightning => (true, true, StatusId.ForkedLightning),
            UmadP4OwnCrosses.ShortBombThenWater => (true, true, StatusId.CompressedWater),
            UmadP4OwnCrosses.LongBombThenLightning => (true, false, StatusId.ForkedLightning),
            UmadP4OwnCrosses.LongBombThenWater => (true, false, StatusId.CompressedWater),
            UmadP4OwnCrosses.LightningThenShortBomb => (false, true, StatusId.ForkedLightning),
            UmadP4OwnCrosses.LightningThenLongBomb => (false, false, StatusId.ForkedLightning),
            UmadP4OwnCrosses.WaterThenShortBomb => (false, true, StatusId.CompressedWater),
            _ => (false, false, StatusId.CompressedWater),
        };

        var bomb = played.Gains(StatusId.AccelerationBomb).Single(row => row["actor"] == own);
        var element = played.Gains(status).Single(row => row["actor"] == own);
        Assert.Multiple(() =>
        {
            Assert.That(UmadPlayed.Time(bomb) < UmadPlayed.Time(element), Is.EqualTo(bombFirst));
            Assert.That(UmadPlayed.Time(bomb) + Lasts(bomb), Is.EqualTo(Fight.BombsAt[bombShort ? 0 : 1]).Within(0.1f));
            Assert.That(UmadPlayed.Time(element) + Lasts(element), Is.EqualTo(Fight.ElementsAt[bombFirst != firstShort ? 0 : 1]).Within(0.25f));
            Assert.That(played.Gains(StatusId.CursedShriek).Any(row => row["actor"] == own),
                Is.EqualTo(crosses is UmadP4OwnCrosses.ShortBombThenLightning or UmadP4OwnCrosses.ShortBombThenWater
                    or UmadP4OwnCrosses.LightningThenLongBomb or UmadP4OwnCrosses.WaterThenLongBomb));
        });
    }

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);

    [Test]
    public void ThePickedWoundIsThePlayersInEverySeat([Values] PartyRole player, [Values] UmadP4OwnFlood flood)
    {
        var own = "";
        var played = Played(o => { Pin(o); o.OwnFlood = flood; }, player, stopAt: 57f,
            probe: p => own = p.Member(player)!.GameObjectId.ObjectId.ToString("X8"));

        Assert.Multiple(() =>
        {
            Assert.That(Has(StatusId.WhiteWound), Is.EqualTo(flood is UmadP4OwnFlood.WhiteBeyondDeath or UmadP4OwnFlood.WhiteAllaganField));
            Assert.That(Has(StatusId.BlackWound), Is.EqualTo(flood is UmadP4OwnFlood.BlackBeyondDeath or UmadP4OwnFlood.BlackAllaganField));
            Assert.That(Has(StatusId.BeyondDeath), Is.EqualTo(flood is UmadP4OwnFlood.WhiteBeyondDeath or UmadP4OwnFlood.BlackBeyondDeath));
            Assert.That(Has(StatusId.AllaganField), Is.EqualTo(flood is UmadP4OwnFlood.WhiteAllaganField or UmadP4OwnFlood.BlackAllaganField));
        });

        bool Has(ushort status) => played.Gains(status).Any(row => row["actor"] == own);
    }

    [Test]
    public void EveryFloodClears([Values(0, 1, 2, 3, 4, 5, 6, 7)] int spot, [Values] bool whiteOnTheLeft, [Values] bool debuffsReal, [Values] bool floodReal)
        => Played(o =>
        {
            o.StartFrom = UmadP4KefkaSaysPhasePart.FloodOfNaught;
            (o.FloodSpot, o.WhiteOnTheLeft, o.ExdeathCast3Real, o.ExdeathCast4Real) = (spot, whiteOnTheLeft, debuffsReal, floodReal);
        }, stopAt: 22f);

    [Test]
    public void EveryStoredSpellComesBackAsPicked([Values] bool thunderReal, [Values] bool blizzardReal, [Values] bool keepsThunder, [Values] bool keepsBlizzard)
    {
        UmadP4KefkaSaysPhaseState? state = null;
        Played(o =>
        {
            o.StartFrom = UmadP4KefkaSaysPhasePart.FloodOfNaught;
            (o.ThunderReal, o.BlizzardReal, o.ReleaseKeepsThunder, o.ReleaseKeepsBlizzard) = (thunderReal, blizzardReal, keepsThunder, keepsBlizzard);
        }, probe: p => state ??= ((Fight)p.Game.ActiveScenario!).State);

        Assert.Multiple(() =>
        {
            Assert.That(state!.Thunder(3).Orb, Is.EqualTo(Orb(thunderReal)));
            Assert.That(state.Ice(3).Orb, Is.EqualTo(Orb(blizzardReal)));
            Assert.That(state.Thunder(4).Orb, Is.EqualTo(Orb(thunderReal == keepsThunder)));
            Assert.That(state.Ice(4).Orb, Is.EqualTo(Orb(blizzardReal == keepsBlizzard)));
        });

        static UmadOrb Orb(bool real) => real ? UmadOrb.True : UmadOrb.Fake;
    }

    // ---- the whole phase

    [Test]
    public void ThePhasePlaysOutWithTheBotsInEverySeat([Values] PartyRole player)
    {
        var played = Played(player: player);

        Assert.That(played.Casts(ActionId.UltimaUpsurge).Select(UmadPlayed.Time), Is.EqualTo(new[] { 88.36f, 127.15f }).Within(0.1f));
    }

    [Test]
    public void ALaterStartPlaysAsAWholeRunDoes()
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<Fight, UmadP4KefkaSaysPhaseStateOverrides>(seed, player: MainTank);
        var later = UmadPlayed.Of<Fight, UmadP4KefkaSaysPhaseStateOverrides>(seed, o => o.StartFrom = UmadP4KefkaSaysPhasePart.FloodOfNaught, MainTank);

        UmadPlayed.SameFrom(whole, later, UmadP4KefkaSaysPhaseParts.FightClock(UmadP4KefkaSaysPhasePart.FloodOfNaught));
    }

    [Test]
    public void TheLaterStartTellsWhatWasReadBeforeIt([Values] bool lies)
    {
        IReadOnlyList<string> lines = [];
        var played = Played(o =>
        {
            Pin(o);
            (o.StartFrom, o.ExdeathCast3Real, o.PartyCalls) = (UmadP4KefkaSaysPhasePart.FloodOfNaught, !lies, false);
        }, MainTank, stopAt: 3f, probe: p => lines = [.. p.Chat]);

        Assert.Multiple(() =>
        {
            Assert.That(lines, Is.SupersetOf(new[]
            {
                "Gaze1: Look OUT.", "Gaze2: Look INSIDE.", "Fire is AOE (dodge)", "Water is DONUT (stay)", "Bomb: STILLNESS",
            }));
            Assert.That(played.Gains(StatusId.KefkaLiesVfx).Single()["detail"], Does.Contain($"param={(lies ? 1121 : 1122)}"));
        });
    }
}
