using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Lala;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick and where the pulses run:
// each side unseen on one seat, tank to ranged, every sign turning clockwise and every Arcane Blight leaving her front; the gap among
// the mines in the south-west, with one, two, two and three mines and the stacks on the tank and the healer; the orb in the north at
// Spatial Tactics, with one to four hits; the bright corner in the north-east with golems at the first and the third row.
public class AaiLalaScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AaiLalaStateOverrides o)
    {
        for (var seat = 0; seat < All.Length; seat++)
        {
            o.FirstUnseen[All[seat]] = o.LastUnseen[All[seat]] = (AaiLalaSide)seat;
            o.FirstTurn[All[seat]] = o.LastTurn[All[seat]] = o.MarchTurn[All[seat]] = AaiLalaTurn.Clockwise;
            o.Mines[All[seat]] = AaiLalaState.MineCards[seat];
            o.MineMarkers[All[seat]] = seat < 2 ? AaiLalaMarker.Yes : AaiLalaMarker.No;
            o.Hits[All[seat]] = (AaiLalaHits)seat;
        }
        (o.MineGap, o.OrbAt, o.BrightCorner, o.GolemRows) = (AaiLalaCorner.SouthWest, AaiLalaWall.North, AaiLalaCorner.NorthEast, AaiLalaGolemRows.FirstAndThird);
        (o.BlightsLeave, o.ArraysTurned, o.FirstOrbOnRun, o.LastOrbIsEarly) = (AaiLalaSide.Front, 0, 0, false);
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.InfernoTheorem, true, [5.80f, 107.90f, 169.14f, 180.30f, 252.34f, 312.73f]),
        (ActionId.ToTheMiddle, false, [12.93f, 29.46f, 131.29f, 264.54f]),
        (ActionId.BlightCone, true, [20.25f, 47.05f, 160.00f, 282.25f]),
        (ActionId.Analysis, true, [31.64f, 266.87f]),
        (ActionId.ArcaneArray, true, [36.78f, 272.00f]),
        (ActionId.FirstPulse, true, [.. Times(2, 40.58f), .. Times(2, 144.49f), .. Times(2, 208.56f), .. Times(2, 275.79f)]),
        (ActionId.NextPulse, false,
        [
            .. Beats(2, 46.74f, 9), .. Beats(2, 150.68f, 9), .. Beats(2, 214.74f, 4), .. Beats(1, 219.55f, 2), .. Beats(2, 281.97f, 9),
        ]),
        (ActionId.Radiance, false, [46.91f, 56.57f, 282.14f, 291.74f]),
        (ActionId.TargetedLightBar, true, [56.21f, 291.39f]),
        (ActionId.TargetedLight, true, [.. Times(4, 56.21f), .. Times(4, 291.39f)]),
        (ActionId.StrategicStrike, true, [67.39f, 118.06f, 244.20f, 302.56f]),
        (ActionId.PlanarTactics, true, [80.58f]),
        (ActionId.ArcaneMineBar, true, [87.65f]),
        (ActionId.ArcaneMine, true, Times(8, 87.65f)),
        (ActionId.SymmetricSurge, false, [.. Times(2, 108.56f), .. Times(2, 235.47f)]),
        (ActionId.SpatialTactics, true, [133.58f]),
        (ActionId.SpatialArray, true, [140.70f]),
        (ActionId.SpatialRadiance, false, [150.86f]),
        (ActionId.InfernoDivide, false, [150.86f, 153.26f, 156.87f, 158.07f, 160.48f, 160.48f]),
        (ActionId.SymmetricSurgeBar, true, [192.49f]),
        (ActionId.ConstructiveFigure, true, [199.62f]),
        (ActionId.ArcanePlot, true, [204.76f]),
        (ActionId.AeroII, true, Times(3, 208.47f)),
        (ActionId.ArcanePoint, true, [216.93f]),
        (ActionId.PowerfulLight, false, Times(4, 222.71f)),
        (ActionId.ExplosiveTheoremBar, true, [226.06f]),
        (ActionId.ExplosiveTheorem, true, Times(4, 226.06f)),
        (ActionId.TelluricTheorem, true, Times(4, 231.68f)),
        (ActionId.MassiveExplosion, false, []),
        (ActionId.MassiveExplosionBeta, false, []),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    private static IEnumerable<float> Beats(int tiles, float from, int beats) => Enumerable.Range(0, beats).SelectMany(beat => Times(tiles, from + 1.204f * beat));

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), Rolled, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    private static readonly (string Name, uint[] AnyOf, float[] At)[] WhateverIsRolled =
    [
        ("Angular Addition", [ActionId.AngularAdditionThree, ActionId.AngularAdditionFive], [15.13f, 41.93f, 154.87f, 277.0f]),
        ("Arcane Blight's bar", [ActionId.BlightFromInFront, ActionId.BlightFromTheRight, ActionId.BlightFromBehind, ActionId.BlightFromTheLeft], [20.25f, 47.05f, 160.00f, 282.25f]),
    ];

    // Which of a bar's forms it is hangs on the roll, when it comes does not.
    [Test]
    public void ABarOfSeveralFormsComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.Multiple(() =>
        {
            foreach (var (name, anyOf, at) in WhateverIsRolled)
                Assert.That(anyOf.SelectMany(action => Times(run, "cast", action)).Order(), Is.EqualTo(at).Within(0.07f), name);
        });
    }

    // What a bar releases comes when it is over.
    [Test]
    public void EveryHitWithABarOfItsOwnComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, at) in new (uint, float[])[]
                     {
                         (ActionId.BlightCone, [26.24f, 53.04f, 165.97f, 288.22f]), (ActionId.TargetedLight, [.. Times(4, 61.68f), .. Times(4, 296.85f)]),
                         (ActionId.ArcaneMine, Times(8, 100.75f)), (ActionId.AeroII, Times(3, 222.45f)), (ActionId.ExplosiveTheorem, Times(4, 231.02f)),
                         (ActionId.TelluricTheorem, Times(4, 236.14f)),
                         (ActionId.FirstPulse, [.. Times(2, 45.53f), .. Times(2, 149.47f), .. Times(2, 213.53f), .. Times(2, 280.77f)]),
                     })
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.35f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        .. new[] { 35.58f, 61.38f, 270.80f, 296.55f }.SelectMany(at =>
            new[] { StatusId.FrontUnseen, StatusId.RightUnseen, StatusId.BackUnseen, StatusId.LeftUnseen }.Select(side => (side, at, 0f, 1))),
        (StatusId.SuppressorAlpha, 86.49f, 22f, 4),
        (StatusId.ForwardMarch, 86.49f, 16f, 4),
        (StatusId.SurgeVector, 86.49f, 22f, 2),
        (StatusId.ForcedMarch, 102.48f, 6.01f, 4),
        (StatusId.MagicVulnerabilityUp, 108.56f, 1f, 4),
        (StatusId.SuppressorBeta, 139.55f, 23f, 4),
        (StatusId.SurgeVector, 198.43f, 37f, 2),
        (StatusId.MagicVulnerabilityUp, 222.71f, 2f, 4),
        (StatusId.MagicVulnerabilityUp, 231.10f, 1f, 4),
        (StatusId.MagicVulnerabilityUp, 235.47f, 1f, 4),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.08f && MathF.Abs(Lasts(r) - lasts) < 0.1f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at} for {lasts}: " + string.Join(", ", gains.Where(r => r["id"] == $"{status}").Select(r => $"{Time(r)} for {Lasts(r)}")));
            }
        });
    }

    // The param is what draws the side on the player.
    [Test]
    public void EachUnseenSideShows()
    {
        var gains = Play(null, Random.Shared.Next()).Rows.Where(r => r["kind"] == "status_gain").ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, param) in new[] { (StatusId.FrontUnseen, 663), (StatusId.BackUnseen, 664), (StatusId.RightUnseen, 665), (StatusId.LeftUnseen, 666) })
                Assert.That(gains.Where(r => r["id"] == $"{status}").Select(r => r["detail"].Split("param=")[1]), Has.All.EqualTo($"{param}"), $"{status}");
            Assert.That(gains.Count(r => ushort.Parse(r["id"]) is >= StatusId.FrontUnseen and <= StatusId.LeftUnseen), Is.EqualTo(16));
        });
    }

    // Two bright arrows an array and as many dim ones as its pulses turn, 4.6 s before the first pulse goes off, and the orbs and the cubes
    // with them.
    [Test]
    public void TheArrowsShow()
    {
        var rows = Play(null, Random.Shared.Next()).Rows;
        var shown = rows.Where(r => r["kind"] == "eobj_spawn").Select(r => (Arrow: r["id"], At: Time(r))).ToList();
        List<float> Come(uint baseId) => rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{baseId}").Select(Time).Order().ToList();

        Assert.That(shown.Where(row => row.Arrow == $"{EObjId.BrightArrow}").Select(row => row.At),
            Is.EqualTo([.. Times(2, 40.98f), .. Times(2, 144.89f), .. Times(2, 208.96f), .. Times(2, 276.19f)]).Within(0.07f));
        Assert.That(shown.Where(row => row.Arrow == $"{EObjId.DimArrow}").Select(row => row.At),
            Is.EqualTo([.. Times(4, 40.98f), .. Times(4, 144.89f), .. Times(1, 208.96f), .. Times(4, 276.19f)]).Within(0.07f));
        Assert.That(Come(BNpcBaseId.ArcaneGlobe), Is.EqualTo([.. Times(2, 40.98f), .. Times(1, 144.89f), .. Times(2, 276.19f)]).Within(0.07f));
        Assert.That(Come(BNpcBaseId.ArcaneFont), Is.Not.Empty.And.All.EqualTo(144.89f).Within(0.07f));
    }

    // A sign on each of the four with the array's first pulses and with the mines, and one on her ahead of each Arcane Blight.
    [Test]
    public void EverySignShowsAtItsTime()
    {
        var run = Play(null, Random.Shared.Next());
        var gains = run.Rows.Where(r => r["kind"] == "status_gain").ToList();
        List<float> Given(params ushort[] either) => gains.Where(r => either.Contains(ushort.Parse(r["id"]))).Select(Time).Order().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Given(StatusId.TimesThree, StatusId.TimesFive), Is.EqualTo(new[] { 45.66f, 86.49f, 280.86f }.SelectMany(at => Times(4, at))).Within(0.08f));
            Assert.That(Given(StatusId.HersTimesThree, StatusId.HersTimesFive), Is.EqualTo(new[] { 18.93f, 45.71f, 158.7f, 280.9f }).Within(0.08f));
        });
    }

    // The count comes with the status and the way it turns only later, with a head marker of its own. The two that carry a stack are
    // marked 5.1 s ahead of it, and each buster's tank and each spread's and each Powerful Light's four as the bar starts.
    [Test]
    public void EveryHeadMarkerComesAtItsTime()
    {
        AaiLalaState? state = null;
        var run = Play(null, Random.Shared.Next(), probe: p => state ??= State(p));
        var marks = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == HeadMarker).ToList();
        List<(float At, PartyRole? On)> Of(params uint[] either) =>
            marks.Where(r => either.Contains(Lockon(r))).Select(r => (Time(r), run.Seats.TryGetValue(r["actor"], out var role) ? role : (PartyRole?)null)).ToList();
        void Come(IEnumerable<(float At, PartyRole? On)> marked, params (float At, PartyRole?[] On)[] expected)
        {
            var given = marked.OrderBy(mark => mark.At).ThenBy(mark => mark.On).ToList();
            var wanted = expected.SelectMany(one => one.On.Order().Select(role => (one.At, On: role))).ToList();
            Assert.That(given.Select(mark => mark.On), Is.EqualTo(wanted.Select(mark => mark.On)), string.Join(", ", given));
            Assert.That(given.Select(mark => mark.At), Is.EqualTo(wanted.Select(mark => mark.At)).Within(0.08f));
        }
        PartyRole?[] four = [.. All.Select(role => (PartyRole?)role)];
        PartyRole?[] her = [null], tank = [MainTank], dps = [MeleeDpsA, PhysRangedDps];

        Assert.Multiple(() =>
        {
            Come(Of(LockonId.SheTurnsClockwise, LockonId.SheTurnsCounterClockwise), (20.17f, her), (46.96f, her), (159.91f, her), (282.17f, her));
            Come(Of(LockonId.TurnsClockwise, LockonId.TurnsCounterClockwise), (50.53f, four), (92.47f, four), (285.76f, four));
            Come(Of(LockonId.Stack), (103.46f, [.. state!.MineMarkers.Select(role => (PartyRole?)role)]), (230.39f, dps));
            Come(Of(LockonId.Buster), (67.39f, tank), (118.06f, tank), (244.20f, tank), (302.56f, tank));
            Come(Of(LockonId.PowerfulLight), (216.84f, four));
            Come(Of(LockonId.Spread), (226.06f, four));
            var lastOrbs = new[] { state.FirstAnalysis, state.SecondAnalysis }.Select(analysis => (AaiLalaAnalysis.FirstOrbsBeat + 9 - analysis.LastOrbsBeat - 1) * 1.204f).ToList();
            Come(Of(LockonId.TookItOnTheUnseenSide), (47.49f, four), (57.15f - lastOrbs[0], four), (62.26f, four), (282.76f, four), (292.33f - lastOrbs[1], four), (297.46f, four));
            Come(Of(LockonId.TookItOnAnother));
            Assert.That(marks.Where(r => Lockon(r) is LockonId.TurnsClockwise or LockonId.TurnsCounterClockwise && MathF.Abs(Time(r) - 92.47f) < 1f)
                .Select(r => (run.Seats[r["actor"]], Lockon(r) == LockonId.TurnsClockwise ? AaiLalaTurn.Clockwise : AaiLalaTurn.CounterClockwise)),
                Is.EquivalentTo(state.MarchSigns.Select(sign => (sign.Key, sign.Value.Arrow))));
        });
    }

    private const string HeadMarker = "0x22";

    private static uint Lockon(Dictionary<string, string> row) => Convert.ToUInt32(row["p"].Split(',')[0], 16);

    [Test]
    public void EachPlayerIsTetheredToHerWhileTargetedLightCharges()
    {
        Dictionary<float, int> seen = [];
        Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var at in new[] { 56.0f, 56.3f, 61.2f, 61.7f, 291.2f, 291.5f, 296.4f, 296.9f })
                if (p.Crossed(at))
                    seen[at] = p.World.Children.OfType<SimTether>().Count(tether => tether is { IsActive: true, TetherId: TetherId.TargetedLight } && tether.A is ISimPartyMember && tether.B == State(p).Lala);
        });

        Assert.That(seen.OrderBy(one => one.Key).Select(one => one.Value), Is.EqualTo(new[] { 0, 4, 4, 0, 0, 4, 4, 0 }));
    }

    // Seconds from what is decided to the number on a player.
    [TestCase(ActionId.InfernoTheorem, 5.80f + 5f, 1.05f)]
    [TestCase(ActionId.PowerfulLight, 222.71f, 0.18f)]
    public void ItsDamageShowsLater(uint action, float hit, float later)
    {
        var shows = Play(null, Random.Shared.Next()).Rows.Where(r => r["kind"] == "impact" && r["id"] == $"{action}").Select(Time).ToList();

        Assert.That(shows, Is.Not.Empty);
        Assert.That(shows.Min(), Is.EqualTo(hit + later).Within(0.1f));
    }

    // She stands a moment, runs there in half a second, faces the way she ran and turns north ahead of her next bar.
    [Test]
    public void SheRunsToTheMiddle()
    {
        Dictionary<float, (Vector2 At, float Facing)> seen = [];
        Vector2 stood = default;
        Play(null, Random.Shared.Next(), Rolled, stopAt: 134f, probe: p =>
        {
            var her = State(p).Lala!;
            if (p.Crossed(131.25f)) stood = her.Position.Flat();
            foreach (var after in new[] { 0.35f, 0.7f, 1.1f, 1.8f, 2.2f })
                if (p.Crossed(131.29f + after)) seen[after] = (her.Position.Flat(), her.Rotation);
        });

        Assert.Multiple(() =>
        {
            Assert.That(stood.Length(), Is.GreaterThan(0.5f), "she followed the tank");
            Assert.That(Vector2.Distance(seen[0.35f].At, stood), Is.LessThan(0.05f));
            Assert.That(seen[0.7f].At.Length(), Is.InRange(0.05f, stood.Length() - 0.05f));
            foreach (var after in new[] { 1.1f, 1.8f, 2.2f }) Assert.That(seen[after].At.Length(), Is.LessThan(0.01f));
            Assert.That(MathF.Cos(seen[1.8f].Facing - MathF.Atan2(-stood.X, -stood.Y)), Is.GreaterThan(0.99f));
            Assert.That(MathF.Cos(seen[2.2f].Facing - Geometry.North), Is.GreaterThan(0.99f));
        });
    }

    [Test]
    public void TheArenaShowsItsEdgeOnce([Values] AaiLalaPart part)
    {
        var run = Play(part, Random.Shared.Next(), stopAt: 14f);
        Assert.That(MapEffects(run, MapEffect.Edge), Is.EqualTo(new[] { (part == AaiLalaPart.Pull ? 11.2f : 0f, MapEffect.Appears) }).Using(SameBeat));
    }

    // Every mine but the gap's shows as they go down and is gone with the first to stand on it.
    [Test]
    public void TheArenaShowsEveryMineUntilItGoesOff()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var tile in AaiLalaTile.Inner)
            {
                var beats = MapEffects(run, tile.MapSlot).Where(beat => beat.At < 191f).ToList();
                if (tile == AaiLalaState.TileOf(AaiLalaCorner.SouthWest))
                {
                    Assert.That(beats, Is.Empty, $"{tile}");
                    continue;
                }
                Assert.That(beats.Select(beat => beat.Flags), Is.EqualTo(new[] { MapEffect.MineAppears, MapEffect.Goes }), $"{tile}");
                Assert.That(beats[0].At, Is.EqualTo(100.75f).Within(0.07f), $"{tile}");
                Assert.That(beats[1].At, Is.InRange(102.5f, 108.5f), $"{tile}");
            }
            Assert.That(Times(run, "ability", ActionId.ArcaneCombustion), Has.Count.EqualTo(8));
        });
    }

    // The runs turn their tiles blue as they come to them, and Powerful Light the four under the players.
    [Test]
    public void TheArenaShowsEveryBlueTile()
    {
        AaiLalaState? state = null;
        var run = Play(AaiLalaPart.SymmetricSurge, Random.Shared.Next(), Rolled, probe: p => state ??= State(p));
        var starts = AaiLalaParts.FightClock(AaiLalaPart.SymmetricSurge);

        Assert.Multiple(() =>
        {
            for (var beat = 0; beat < state!.Plot.Beats; beat++)
                foreach (var tile in state.Plot.At(beat))
                    Assert.That(MapEffects(run, tile.MapSlot), Is.EqualTo(new[] { (213.53f + 1.204f * beat - starts, MapEffect.Appears), (239.0f - starts, MapEffect.Goes) }).Using(SameBeat), $"{tile}");
            var left = AaiLalaTile.All.Where(tile => Enumerable.Range(0, state.Plot.Beats).All(beat => !state.Plot.At(beat).Contains(tile))).ToList();
            Assert.That(left, Has.Count.EqualTo(13));
            Assert.That(left.Count(tile => MapEffects(run, tile.MapSlot).Any(beat => MathF.Abs(beat.At + starts - 222.71f) < 0.07f)), Is.EqualTo(4));
        });
    }

    private static List<(float At, uint Flags)> MapEffects(Played run, int slot) => run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{slot}")
        .Select(r => (Time(r), Convert.ToUInt32(r["detail"].Split("flags=0x")[1], 16))).ToList();

    private static readonly Comparison<(float At, uint Flags)> SameBeat = (one, other) => one.Flags == other.Flags && MathF.Abs(one.At - other.At) < 0.07f ? 0 : 1;

    // Only while the tank is in her reach, which the march takes it out of.
    [Test]
    public void SheSwingsOnHerBeat()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack);

        Assert.That(swings, Is.EqualTo(new[]
        {
            3.67f, 11.73f, 29.33f, 64.28f, 67.31f, 75.39f, 78.42f, 86.45f, 106.64f, 115.70f, 123.77f, 126.77f, 129.78f,
            176.22f, 179.28f, 187.32f, 190.36f, 198.41f, 204.48f, 210.48f, 213.51f, 216.55f, 224.61f, 232.72f, 235.72f, 238.75f, 241.77f,
            249.86f, 257.90f, 260.95f, 263.98f, 299.43f, 302.46f, 310.52f, 318.56f,
        }).Within(0.07f));
    }

    private static readonly AaiLalaPart[] LaterParts = [.. AaiLalaParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AaiLalaPart part)
    {
        var starts = AaiLalaParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // Six seconds in, a later start stands as the whole fight does then.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AaiLalaPart part)
    {
        var seed = Random.Shared.Next();
        var at = AaiLalaParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Lala, whole!.Lala), Is.LessThan(1.5f), $"her at {later.Lala} for {whole.Lala}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Lala, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var her = State(p).Lala!;
        return new Stood(her.Position.Flat(), (her.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => At(p, role)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    internal static AaiLalaState State(ScenarioProbe p) => ((AaiLalaScenario)p.Game.ActiveScenario!).LastState!;

    internal static Vector2 At(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();

    // The room's floor is 300 yalms down.
    [Test]
    public void EverythingComesOnTheRoomsFloor()
    {
        var placed = Play(null, Random.Shared.Next()).Rows.Where(r => r["kind"] is "cast" or "ability" or "eobj_spawn" or "spawn" && r["y"].Length > 0).ToList();

        Assert.That(placed, Has.Count.GreaterThan(50));
        Assert.That(placed.Where(r => MathF.Abs(float.Parse(r["y"], CultureInfo.InvariantCulture) + 300f) > 0.05f).Select(r => $"{r["t"]} {r["kind"]} {r["id"]} at {r["y"]}"), Is.Empty);
    }

    // ---- the bots' clean run, whatever is rolled

    // Each goes the way its sign turns it from where it faced, one speed and one length for all, the player as the bots.
    [Test]
    public void EachMarchesTheWayItsSignTurnsIt([ValueSource(nameof(All))] PartyRole player)
    {
        var starts = AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics);
        Dictionary<PartyRole, (Vector2 From, float Facing)> setOff = [];
        Dictionary<PartyRole, Vector2> halfway = [], ended = [];
        AaiLalaState? state = null;
        Play(AaiLalaPart.PlanarTactics, Random.Shared.Next(), player: player, stopAt: 108.6f - starts, probe: p =>
        {
            state ??= State(p);
            if (p.Crossed(102.46f - starts)) setOff = All.ToDictionary(role => role, role => (At(p, role), p.Member(role)!.Rotation));
            if (p.Crossed(105.48f - starts)) halfway = All.ToDictionary(role => role, role => At(p, role));
            if (p.Crossed(108.52f - starts)) ended = All.ToDictionary(role => role, role => At(p, role));
        });

        Assert.Multiple(() =>
        {
            foreach (var role in All)
            {
                var heads = setOff[role].Facing + state!.MarchSigns[role].Turn.Way();
                var way = new Vector2(MathF.Sin(heads), MathF.Cos(heads));
                Assert.That(Vector2.Distance(halfway[role], setOff[role].From + way * 12f), Is.LessThan(1.3f), $"{role} halfway");
                Assert.That(Vector2.Distance(ended[role], setOff[role].From + way * 24f), Is.LessThan(0.8f), $"{role}");
            }
        });
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AaiLalaScenario> Fight(PartyRole player, AaiLalaPart part, Action<AaiLalaStateOverrides>? tweak = null)
        => Negative<AaiLalaScenario>(player).Overrides<AaiLalaStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AaiLalaScenario> InsideThePart(PartyRole player, AaiLalaPart part, float at, Vector2 to, float? facing = null)
        => Fight(player, part).TeleportAt(at - AaiLalaParts.FightClock(part), to, facing);

    // Beside whoever it is, from `at` on.
    private static NegativeRun<AaiLalaScenario> Beside(PartyRole other, PartyRole player, AaiLalaPart part, float at)
    {
        var starts = AaiLalaParts.FightClock(part);
        return Fight(player, part).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, At(p, other)));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), 0f));

    // Every way off the middle has a mine on it.
    [Test]
    public void AMineTooManyWipesTheParty()
        => InsideThePart(MainTank, AaiLalaPart.PlanarTactics, 101.5f, Vector2.Zero).ShouldKill(ActionId.MassiveExplosion, All);

    // It goes off as the explosion instead of its own hit, on its own tile.
    [Test]
    public void AMineTooManyGoesOffAsAMassiveExplosion()
    {
        var run = Broken(MainTank, AaiLalaPart.PlanarTactics, 101.5f, Vector2.Zero, 109f);
        var first = run.Rows.First(r => r["kind"] == "ability" && r["id"] == $"{ActionId.MassiveExplosion}");
        var tile = AaiLalaTile.Under(new(float.Parse(first["x"], CultureInfo.InvariantCulture) - 200f, float.Parse(first["z"], CultureInfo.InvariantCulture)));

        Assert.That(AaiLalaTile.Inner, Does.Contain(tile));
        Assert.That(Times(run, "ability", ActionId.ArcaneCombustion), Has.Count.LessThan(8));
    }

    // It leaves the floor with its mine still to go, and that sets its stack off.
    [Test]
    public void ADeathWithSuppressorAlphaLeftWipesTheParty()
        => InsideThePart(MainTank, AaiLalaPart.PlanarTactics, 102.2f, new(-13.2f, 5.3f), Geometry.South)
            .ShouldKill(TheEnvironment, MainTank).ShouldKill(ActionId.MassiveExplosion, RegenHealer, MeleeDpsA, PhysRangedDps);

    // It walks along the wall, past every mine.
    [Test]
    public void AMineTooFewWipesTheParty()
        => InsideThePart(MainTank, AaiLalaPart.PlanarTactics, 102.2f, new(-18f, -17f), Geometry.North).ShouldKill(ActionId.MassiveExplosion, All);

    [Test]
    public void AMarchPastTheEdgeKills()
        => InsideThePart(MainTank, AaiLalaPart.PlanarTactics, 102.2f, new(-13.2f, 5.3f), Geometry.South).ShouldKill(TheEnvironment, MainTank);

    [Test]
    public void AStackTakenAloneKills()
        => Fight(MainTank, AaiLalaPart.PlanarTactics).FreezeAt(102f - AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics))
            .At(108.53f - AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics), p => Stand(p, MainTank, new(-17f, -17f))).ShouldKill(ActionId.SymmetricSurge, MainTank);

    [Test]
    public void BothStacksInOnePlaceKill()
        => Fight(MainTank, AaiLalaPart.PlanarTactics).FreezeAt(102f - AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics))
            .At(108.53f - AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics), p => Stand(p, MainTank, At(p, RegenHealer)))
            .ShouldKill(ActionId.SymmetricSurge, MainTank, RegenHealer, PhysRangedDps);

    // It takes the orb and one cube, and nothing more.
    [Test]
    public void AHitTooFewWipesTheParty()
        => InsideThePart(PhysRangedDps, AaiLalaPart.SpatialTactics, 150f, new(-6f, 0f)).ShouldKill(ActionId.MassiveExplosionBeta, All);

    [Test]
    public void ABlueTileKills()
        => InsideThePart(PhysRangedDps, AaiLalaPart.SymmetricSurge, 219f, new(16f, 0f)).ShouldDieOfStatus(StatusId.Bleeding, PhysRangedDps);

    [Test]
    public void TwoUnderPowerfulLightOnOneTileDie()
        => Beside(MainTank, RegenHealer, AaiLalaPart.SymmetricSurge, 222.6f).ShouldKill(ActionId.PowerfulLight, MainTank, RegenHealer);

    [Test]
    public void TwoExplosiveTheoremsOnOnePlayerKill()
        => Beside(MainTank, RegenHealer, AaiLalaPart.SymmetricSurge, 230.6f).ShouldKill(ActionId.ExplosiveTheorem, MainTank, RegenHealer);

    [Test]
    public void AnUncoveredStrategicStrikeKillsTheTank()
        => Fight(MainTank, AaiLalaPart.Analysis).FreezeAt(67f - AaiLalaParts.FightClock(AaiLalaPart.Analysis)).WithMitigationChecks()
            .ShouldKill(ActionId.StrategicStrike, MainTank);

    [Test]
    public void ArcaneBlightKills()
        => InsideThePart(PhysRangedDps, AaiLalaPart.Pull, 25.5f, new(0f, 6f)).ShouldKill(ActionId.BlightCone, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void ARunsFirstPulseKills()
        => InsideThePart(PhysRangedDps, AaiLalaPart.Analysis, 44.8f, new(-16f, -16f)).ShouldKill(ActionId.FirstPulse, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void APulseFurtherOnKills()
        => InsideThePart(PhysRangedDps, AaiLalaPart.Analysis, 48.7f, new(8f, -16f)).ShouldKill(ActionId.NextPulse, PhysRangedDps).ShouldKillNoOneElse();

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("a mine going down", MainTank, AaiLalaPart.PlanarTactics, 100.2f, Vector2.Zero, 101.8f, AaiLalaActions.ArcaneMine),
        Lived("a golem's line", PhysRangedDps, AaiLalaPart.SymmetricSurge, 222f, new(8f, -8f), 223.6f, AaiLalaActions.AeroII),
        Lived("a circle left behind", RegenHealer, AaiLalaPart.SymmetricSurge, 235.4f, new(-3f, -10.9f), 237.4f, AaiLalaActions.TelluricTheorem),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AaiLalaPart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AaiLalaPart part, float at, Vector2 to, float until, EnemyAction action)
        => TakesADamageDown(Broken(player, part, at, to, until), player, action.DeathExplanation!);

    // The tank stands with the seat that takes four and has one to give.
    [Test]
    public void AHitTooManyLeavesADamageDown()
        => TakesADamageDown(Broken(MainTank, AaiLalaPart.SpatialTactics, 150f, new(6f, 0f), 152f), MainTank, "was hit once more than Subtractive Suppressor Beta had stacks");

    // The side its Unseen names has to face the orb, by 45 degrees either way. The tank's is its front.
    [TestCase(0f, true)]
    [TestCase(43f, true)]
    [TestCase(-43f, true)]
    [TestCase(47f, false)]
    [TestCase(-47f, false)]
    [TestCase(180f, false)]
    public void RadianceIsTakenOnTheUnseenSide(float degreesOff, bool passes)
        => Turned(46.4f, new(-1.8f, -1.8f), new(-8f, -16f), degreesOff, 48f, passes, AaiLalaActions.Radiance);

    // By then a clockwise sign has turned it to the right, which faces the middle with the front a quarter counterclockwise of it.
    [TestCase(90f, true)]
    [TestCase(47f, true)]
    [TestCase(133f, true)]
    [TestCase(0f, false)]
    [TestCase(-90f, false)]
    [TestCase(180f, false)]
    public void TargetedLightIsTakenOnTheTurnedSide(float degreesOff, bool passes)
        => Turned(61f, new(0f, -5f), Vector2.Zero, degreesOff, 62.6f, passes, AaiLalaActions.TargetedLight);

    private static void Turned(float at, Vector2 stands, Vector2 source, float degreesOff, float until, bool passes, EnemyAction action)
    {
        var starts = AaiLalaParts.FightClock(AaiLalaPart.Analysis);
        var facing = MathF.Atan2(source.X - stands.X, source.Y - stands.Y) + degreesOff * MathF.PI / 180f;
        var run = Play(AaiLalaPart.Analysis, Random.Shared.Next(), Rolled, MainTank, [new Takeover(at - starts, stands, facing)], until - starts, passes: passes);
        if (passes) Assert.That(run.Failures, Is.Empty);
        else TakesADamageDown(run, MainTank, action.DeathExplanation!);
        var mark = run.Rows.Last(r => r["kind"] is "ac" or "ac_self" && r["id"] == HeadMarker && run.Seats.GetValueOrDefault(r["actor"], RegenHealer) == MainTank);
        Assert.That(Lockon(mark), Is.EqualTo(passes ? LockonId.TookItOnTheUnseenSide : LockonId.TookItOnAnother));
    }

    private static void TakesADamageDown(Played run, PartyRole player, string why)
    {
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down: " + string.Join("; ", run.Failures));
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AaiLalaActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {why}" }));
    }

    // ---- helpers

    private static Played Broken(PartyRole player, AaiLalaPart part, float at, Vector2 to, float until)
    {
        var starts = AaiLalaParts.FightClock(part);
        return Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(at - starts, to)], until - starts, passes: false);
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AaiLalaPart? part, int seed, Action<AaiLalaStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AaiLalaScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AaiLalaStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
