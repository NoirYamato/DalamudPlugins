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

// Each player's projection in a Fate Calibration: it shows the role dealt to its player and decides nothing. Spawned
// hidden SpawnedAheadOfItsShow before its tether, it is stood beside its player and tethered from it, then shown by a
// warp-in. The dealt order's slots: 0-2 nothing, 3-5 Aggravated Assault, 6 the defamation, 7 Shared Sentence. A seat
// dead by the spawn has no projection, one dead by the tethers has its projection taken away (UNVERIFIED), and one whose
// spawn failed or has not arrived by then takes no tether. UNVERIFIED: which projections show the two orders (the three
// nothings' here; the sources say "three projections" and "the remaining projections").
public sealed class TeaP4Projections(TeaP4PerfectAlexander fight)
{
    private const int Nothings = 3, AssaultsFrom = 3, Assaults = 3, Defamation = 6, SharedSentence = 7;

    private readonly Dictionary<PartyRole, SimEnemy> projections = [];
    private readonly List<SimTether> tethers = [];
    private IReadOnlyList<PartyRole> dealt = [];

    public void Project(float tethersAt, float showAt, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        dealt = order;
        fight.At(tethersAt - P4Duration.SpawnedAheadOfItsShow, () =>
        {
            if (!fight.Played) return;
            foreach (var seat in order)
                if (Living(seat) is { } member && fight.World.SpawnEnemy(Config(member)) is { } projection)
                    projections[seat] = projection;
        }, file, line);
        fight.At(tethersAt, () =>
        {
            if (!fight.Played) return;
            foreach (var seat in order)
            {
                if (!projections.TryGetValue(seat, out var projection)) continue;
                if (projection.PacketSpawnFailed || projection.PacketSpawnPending || Living(seat) is not { } member)
                {
                    projection.Despawn();
                    projections.Remove(seat);
                    continue;
                }
                projection.SetPosition(Beside(member));
                tethers.Add(fight.World.Tether(member, projection, P4TetherId.Projection));
            }
        }, file, line);
        fight.At(showAt, () =>
        {
            if (!fight.Played) return;
            foreach (var projection in projections.Values) projection.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }, file, line);
    }

    public SimEnemy? ProjectionOf(PartyRole seat) => projections.GetValueOrDefault(seat);

    public void ShowTheFirstOrder(float at, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, 0, Nothings, order == TeaP4Order.Motion ? P4ActionId.ShownFirstMotion : P4ActionId.ShownFirstStillness, file, line);

    public void ShowTheDefamation(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played && Slot(Defamation) is { } projection)
                fight.CastFromHelper(P4ActionId.ShownDefamation, at: projection.Placement());
        }, file, line);

    public void ShowTheSharedSentence(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, SharedSentence, 1, P4ActionId.ShownSharedSentence, file, line);

    public void ShowTheAggravatedAssaults(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, AssaultsFrom, Assaults, P4ActionId.ShownAssault, file, line);

    // From the safe clone, which keeps facing the middle.
    public void ShowTheSecondOrder(float at, TeaP4Order order, float safeClone, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Clones.On(safeClone) is not { } clone) return;
            foreach (var projection in Slots(0, Nothings))
                clone.Cast(order == TeaP4Order.Motion ? Actions.ShownSecondMotion : Actions.ShownSecondStillness, projection);
        }, file, line);

    // Every tether goes first, then each projection fades out.
    public void Leave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var tether in tethers) tether.Despawn();
            tethers.Clear();
            foreach (var projection in projections.Values) projection.FadeOut();
            projections.Clear();
        }, file, line);

    private void ShowAt(float at, int from, int count, uint actionId, string file, int line)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var projection in Slots(from, count)) fight.CastFromHelper(actionId, projection, projection.Placement());
        }, file, line);

    private IEnumerable<SimEnemy> Slots(int from, int count)
        => Enumerable.Range(from, count).Select(Slot).OfType<SimEnemy>();

    private SimEnemy? Slot(int slot) => slot < dealt.Count ? ProjectionOf(dealt[slot]) : null;

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    private static Placement Beside(SimCharacter member)
        => new(member.Position + new Vector3(P4Geometry.ProjectionBeside, 0f, 0f), member.Rotation);

    private static EnemySpawnConfig Config(SimCharacter member) => new(
        BNpcBaseId: P4ActorId.Projection,
        Level: TeaConstants.Level,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: Beside(member),
        IsHostile: false,
        Appearance: P4Appearance.Projection);
}

// Fate Calibration's clones of him, past the rim, each turned to the middle: all four tell the first order, the safe one
// alone the second, and each of the other three shows a cross and fires it later, west to east. A clone whose spawn
// failed is left out of every cast. UNVERIFIED: that they face the middle, and the order they fire in, which no source
// gives.
public sealed class TeaP4Clones(TeaP4PerfectAlexander fight)
{
    private readonly Dictionary<float, SimEnemy> clones = [];
    private readonly Dictionary<float, float> firesAt = [];

    // Each firing clone's cross drawn from its show until it fires, from a helper on the clone with a borrowed row's omen
    // (P4ActionId.CrossOmen), timed by FireTheirCrosses as the part's lines are added. Off, only the clones' facing tells
    // where the crosses fall.
    internal bool CrossOmens { get; set; } = true;

    // Shown at `at`.
    public void Spawn(float at, IReadOnlyList<float> bearings, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at - P4Duration.SpawnedAheadOfItsShow, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in bearings)
                if (fight.World.SpawnEnemy(Config(bearing)) is { } clone) clones[bearing] = clone;
        }, file, line);
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in bearings)
                On(bearing)?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }, file, line);
    }

    public SimEnemy? On(float bearing)
        => clones.TryGetValue(bearing, out var clone) && clone is { PacketSpawnFailed: false, PacketSpawnPending: false } ? clone : null;

    // Every clone but the safe one, west to east.
    public static IReadOnlyList<float> FiringOrder(float safeClone)
        => P4Geometry.AlphaCloneBearings.Where(bearing => bearing != safeClone)
               .OrderBy(bearing => MathF.Sin(float.DegreesToRadians(bearing))).ToList();

    public void TellTheFirstOrder(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in clones.Keys) On(bearing)?.Cast(Actions.CloneFirstTell);
        }, file, line);

    public void TheSafeOneTells(float at, float safeClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) On(safeClone)?.Cast(Actions.SafeCloneTell);
        }, file, line);

    public void ShowTheirCrosses(float first, float second, float third, float safeClone, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        var order = FiringOrder(safeClone);
        float[] shows = [first, second, third];
        for (var nth = 0; nth < order.Count; nth++)
        {
            var bearing = order[nth];
            fight.At(shows[nth], () =>
            {
                if (!fight.Played || On(bearing) is not { } clone) return;
                clone.Cast(Actions.ShownCross);
                if (!CrossOmens || !firesAt.TryGetValue(bearing, out var fires)) return;
                var bar = fires - fight.World.Events.Elapsed - CastSpec.ActionEffectOffset;
                if (bar > 0f) clone.CastFromHelper(Actions.CrossOmen with { Cast = new() { CastSecondsOverride = bar } });
            }, file, line);
        }
    }

    public void FireTheirCrosses(float first, float second, float third, float safeClone, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        var order = FiringOrder(safeClone);
        float[] fires = [first, second, third];
        for (var nth = 0; nth < order.Count; nth++)
        {
            var bearing = order[nth];
            firesAt[bearing] = fires[nth];
            fight.At(fires[nth], () =>
            {
                fight.Presses.CatchUp();
                if (fight.Played) On(bearing)?.Cast(Actions.Sacrament);
            }, file, line);
        }
    }

    public void Leave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var clone in clones.Values) clone.FadeOut();
            clones.Clear();
        }, file, line);

    private static EnemySpawnConfig Config(float bearing) => new(
        BNpcBaseId: P4ActorId.PerfectAlexanderBase,
        NameId: P4ActorId.PerfectAlexanderName,
        Level: TeaConstants.Level,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius), 0f).Face(Vector3.Zero));
}
