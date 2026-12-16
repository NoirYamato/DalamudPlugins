using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

// Almighty Judgment and the Irresistible Grace after it. Each Judgment telegraphs its three waves one after another from
// helpers on their squares, then sets them off in the same order: whoever stands within a wave's circle of one of its
// squares as it goes off dies. Grace is cast at its target and shared by everyone within its circle as it goes off: too
// few, and all of them die. A tank under its invulnerability is spared both (UNVERIFIED: TEA's rule for a hit nobody was
// seen to take so). Read on the user's one clear.
public sealed class TeaP4Judgment(TeaP4PerfectAlexander fight)
{
    internal const string CaughtInAlmightyJudgment =
        "Caught in Almighty Judgment: each wave goes off on the squares it telegraphed, in the order they showed";
    internal const string TooFewInGrace =
        "Shared Irresistible Grace with too few: the whole party stacks on its target";

    // Each Judgment's waves in the order they go, for the strat's read, from its bar on.
    public IReadOnlyList<int>? Waves { get; private set; }

    public static IReadOnlyList<int> WavesFrom(int first) => [.. Enumerable.Range(0, 3).Select(k => (first + k) % 3)];

    public static IEnumerable<Vector2> Squares(int wave) => P4Geometry.AlmightyJudgmentWaves[wave].Select(P4Geometry.AlmightyJudgmentCellAt);

    public void AlmightyJudgment(float at, int firstWave, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var waves = WavesFrom(firstWave);
        fight.At(at, () =>
        {
            Waves = waves;
            if (fight.Played && fight.Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(Actions.AlmightyJudgment);
        }, file, line);
        for (var k = 0; k < waves.Count; k++)
        {
            var wave = waves[k];
            fight.At(at + P4Duration.AlmightyJudgmentTelegraphs[k], () =>
            {
                if (!fight.Played) return;
                foreach (var square in Squares(wave)) fight.CastFromHelper(Actions.AlmightyJudgmentTelegraph, at: OnTheFloor(square));
            }, file, line);
            fight.At(at + P4Duration.AlmightyJudgmentGoesOff[k], () => GoesOff(wave), file, line);
        }
    }

    // Slot 6 as the second Judgment nears (P4MapEffect.AheadOfTheSecondJudgment), until his fall puts it back.
    public void TheFloorAheadOfTheSecondJudgment(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var (state, slot) = P4MapEffect.AheadOfTheSecondJudgment;
            fight.World.Map.AddEffect(state, slot);
        }, file, line);

    // At the first living seat of `order`, as its bar starts.
    public void IrresistibleGrace(float at, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            if (order.Select(seat => fight.World.Party.Get(seat)).FirstOrDefault(member => member is not null && member.IsAlive()) is not { } target) return;
            alexander.Cast(Actions.IrresistibleGrace, target);
            fight.World.Events.Add(Actions.IrresistibleGrace.ResolvesAfter(), () => GraceLandsOn(target), file, line);
        }, file, line);

    private void GoesOff(int wave)
    {
        fight.Presses.CatchUp();
        if (!fight.Played) return;
        var squares = Squares(wave).ToList();
        foreach (var square in squares) fight.CastFromHelper(Actions.AlmightyJudgmentHit, at: OnTheFloor(square));
        var verdicts = new Verdicts();
        foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive() && !TeaParty.Invulnerable(member)))
            if (squares.Any(square => Vector2.Distance(Flat(member.Position), square) <= P4Geometry.AlmightyJudgmentRadius))
                verdicts.Kill(member, P4ActionId.AlmightyJudgmentHit, CaughtInAlmightyJudgment);
        verdicts.Deal();
    }

    // UNVERIFIED that a dead target's Grace still goes off where it fell; here it goes off on its target wherever it is.
    private void GraceLandsOn(SimCharacter target)
    {
        fight.Presses.CatchUp();
        if (!fight.Played) return;
        var sharing = fight.World.Party.ActiveMembers()
            .Where(member => member.IsAlive() && Vector2.Distance(Flat(member.Position), Flat(target.Position)) <= P4Geometry.GraceRadius).ToList();
        if (sharing.Count >= P4Rules.GraceNeedsAtLeast) return;
        var verdicts = new Verdicts();
        foreach (var member in sharing.Where(member => !TeaParty.Invulnerable(member)))
            verdicts.Kill(member, P4ActionId.IrresistibleGrace, TooFewInGrace);
        verdicts.Deal();
    }

    private static Placement OnTheFloor(Vector2 spot) => new(new Vector3(spot.X, 0f, spot.Y), 0f);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}

// Temporal Interference, then Temporal Prison: the jails light one after another, each jailing a player as it finishes,
// until he falls. No health is played, so he falls when he did on the user's one clear (TeaP4PerfectAlexanderScenario);
// the enrage at the bar's end is not played.
public sealed class TeaP4Prison(TeaP4PerfectAlexander fight)
{
    // The jails' ActorControl 413 (state, bitmask) on the arena's clocks (P4ArenaClock), each bit one of their timelines:
    // ready as Interference ends (clock1_on2), one lighting (clock1_on3), one shut on its player (clock1_stop), and all
    // put back to running as he falls (clock1_on).
    private const uint Ready = 0x10, ReadyMask = 0x20, Lighting = 0x400, LightingMask = 0x840, Shut = 0x1000, ShutMask = 0x2000;
    private const uint Running = 0x1, RunningMask = 0x1;

    // The slots as he falls.
    private static readonly (uint State, byte Slot)[] AtHisFall = [(0x00080004, 1), (0x00040004, 4), (0x00040004, 6), (0x00010001, 5)];
    private const float TheFloorAfterHisFall = 0.1f;
    private const float BarRunsPastHisFall = 0.1f;

    public void TemporalInterference(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            fight.AutoAttacks.Stop();
            alexander.Cast(Actions.TemporalInterference);
        }, file, line);

    public void JailsReady(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var jail in Jails()) jail.PlayBeat(Ready, ReadyMask);
        }, file, line);

    // The jails light from the last of the arena's eight back, each jailing the next living seat of `order` not yet
    // jailed as it shuts (UNVERIFIED which jail stands for whom: the jailed player is not moved to it). Nothing is
    // scheduled past his fall, `until`: its bar, 41.7 s in the fight, runs only until just past it, since a cancelled
    // cast's resolve stays queued and would hold the run open until the bar's end.
    public void TemporalPrison(float at, float until, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at, () =>
        {
            if (fight.Played && fight.Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(Actions.TemporalPrison with { Cast = new() { CastSecondsOverride = until - at + BarRunsPastHisFall } });
        }, file, line);
        var jailed = new HashSet<PartyRole>();
        for (var k = 0; k < PerRole.All.Length; k++)
        {
            var index = k;
            var lights = at + P4Duration.FirstJailLightsAfterThePrison + k * P4Duration.JailsEvery;
            if (lights >= until) break;
            fight.At(lights, () =>
            {
                if (fight.Played && JailFrom(index) is { } jail) jail.PlayBeat(Lighting, LightingMask);
            }, file, line);
            if (lights + P4Duration.JailLightsFor >= until) continue;
            fight.At(lights + P4Duration.JailLightsFor, () =>
            {
                if (!fight.Played) return;
                JailFrom(index)?.PlayBeat(Shut, ShutMask);
                foreach (var seat in order.Where(seat => !jailed.Contains(seat)))
                {
                    if (fight.World.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
                    jailed.Add(seat);
                    member.StopMoving();
                    member.AddStatus(P4StatusId.TemporalDisplacement);
                    return;
                }
            }, file, line);
        }
    }

    // He falls: his bar stops, the jails go back and the jailed are let go.
    public void Falls(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            fight.Fall();
            foreach (var jail in Jails()) jail.PlayBeat(Running, RunningMask);
            foreach (var member in fight.World.Party.ActiveMembers()) member.RemoveStatus(P4StatusId.TemporalDisplacement);
        }, file, line);
        fight.At(at + TheFloorAfterHisFall, () =>
        {
            if (!fight.Fallen) return;
            foreach (var (state, slot) in AtHisFall) fight.World.Map.AddEffect(state, slot);
        }, file, line);
    }

    private SimEventObject? JailFrom(int index)
    {
        var jails = Jails();
        return index < jails.Count ? jails[jails.Count - 1 - index] : null;
    }

    private List<SimEventObject> Jails()
        => [.. fight.World.Children.OfType<SimEventObject>().Where(eobj => eobj.IsAlive && eobj.EObjRowId == P4ActorId.ArenaObject)];
}
