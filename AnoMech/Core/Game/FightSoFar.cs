using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.Game;

public enum Leaving
{
    // On its last point of health and off the field.
    Gone,
    // Dead, and then off the field.
    Dies,
    // On its last point of health, and there to the end of the fight.
    Stays,
}

// What the bosses of a phase before do while they stand in it.
public delegate void Act(IReadOnlyList<SimEnemy> bosses);

public static class Acts
{
    // An action of the game's whose animation is a hit clip alone, with nothing to see or hear.
    private const ushort ShowsNothing = 27941;

    // Called off a moment in.
    public static Act[] Bar(uint actionId, int boss = 0) =>
        [bosses => bosses[boss].Cast(actionId), bosses => bosses[boss].CancelCast(CastCancelReason.Silent)];

    // On nobody. UNVERIFIED: that the client takes what it plays from the header's animation alone.
    public static Act Performs(params uint[] actionIds) => bosses =>
    {
        foreach (var actionId in actionIds)
            bosses[0].Casting.NativeActionEffect(actionId, 0f, ShowsNothing, 0, ActionType.Action, 0);
    };

    public static Act Takes(ushort statusId) => bosses => bosses[0].AddStatus(statusId);

    public static Act Targetable(bool targetable, int boss = 0) => bosses => bosses[boss].SetTargetable(targetable);
}

// One of the phases before: the bosses, by BNpcBase, that stood in it, and how they left it. One that stayed from a phase
// before that stands in it again.
public sealed record PhaseBefore(params uint[] Bosses)
{
    public Leaving Leaving { get; init; }

    // The scenario's own actor for one the fight sees again, unseen until its part comes.
    public SimEnemy? Again { get; init; }

    // In turn, a moment apart, for a phase that waits for them.
    public IReadOnlyList<Act> Acts { get; init; } = [];

    // For one that stays: the fight's later actor of it, whose place it keeps, beneath it.
    public Func<SimEnemy?>? Beneath { get; init; }
}

// What the phases before a later start would have shown in the fight's actors, so that anything that follows the fight by
// them takes up the phase the run starts in: each phase's bosses in turn stand in the fight for a moment and leave it, the
// pull's first. The stand-ins are unseen, on no list and far beneath the floor, out of the player's reach.
public sealed class FightSoFar(SimWorld world, params PhaseBefore[] before)
{
    private static readonly Placement OutOfReach = new(new Vector3(0f, -60f, 0f), 0f);
    // The helpers' model, which has no mesh.
    private const uint UnseenModel = 480;
    // UNVERIFIED: how soon after its spawn the client has one targetable.
    private const float OpenerStands = 0.5f;
    private const float Step = 0.1f;
    private const float LookEvery = 0.05f;
    private const int Looks = 40;

    private readonly List<(SimEnemy Enemy, Func<SimEnemy?> Over)> beneath = [];
    private readonly List<(Action Does, float Lasts)> steps = [];

    // One that is there from the pull to the end of the fight, whatever the phase. Where the scenario spawns one of its own for
    // a mechanic, it keeps beneath that.
    public uint? Throughout { get; init; }

    // Spawns the phase's own actor of a boss that also has a stand-in, once the client has that: whichever comes first is
    // taken for the boss.
    public Action? Second { get; init; }

    // Once the client has `here`, the phase's own bosses. Those of them in `spent` end the phase before on their last point
    // of health and are healed for this one. `then` runs once it is all over.
    public void Show(IReadOnlyList<SimEnemy?> here, IReadOnlyList<SimEnemy?>? spent = null, Action? then = null)
    {
        if (Throughout is { } always && StandIn(always) is { } marker)
            beneath.Add((marker, () => world.Children.OfType<SimEnemy>().LastOrDefault(enemy => enemy.BNpcBaseId == always && enemy != marker)));
        var staying = new Dictionary<uint, SimEnemy>();
        var phases = before.Select(phase => (Phase: phase, Bosses: BossesOf(phase, staying))).ToList();
        var enemies = phases.SelectMany(phase => phase.Bosses).Select(boss => boss.Enemy).ToList();
        if (Second is { } second) OnceTheyLand(enemies, Looks, second);

        steps.Clear();
        Then(() => EachOf(spent, enemy => enemy.ShowHealth(LastPointOf(enemy))), 0f);
        foreach (var (phase, bosses) in phases) Then(phase, bosses, opens: phase == before[0]);
        Then(() => { }, Step);
        Then(() =>
        {
            EachOf(spent, enemy => enemy.ShowHealth(1f));
            then?.Invoke();
        }, 0f);
        OnceTheyLand([.. enemies, .. here], Looks, () => Take(0));
    }

    private void Then(PhaseBefore phase, List<Boss> bosses, bool opens)
    {
        var enemies = bosses.Select(boss => boss.Enemy).ToList();
        Then(() => enemies.ForEach(enemy => enemy.SetTargetable(true)), opens ? OpenerStands : Step);
        if (enemies.Count > 0) foreach (var act in phase.Acts) Then(() => act(enemies), Step);
        Then(() => enemies.ForEach(enemy => Leave(phase, enemy)), Step);
        Then(() => bosses.ForEach(boss => TakeAway(phase, boss)), 0f);
    }

    private void Then(Action does, float lasts) => steps.Add((does, lasts));

    // Each step sets the next going, so that no frame, however long, takes two: whatever follows the fight looks once a frame.
    private void Take(int nth)
    {
        for (; nth < steps.Count; nth++)
        {
            steps[nth].Does();
            if (steps[nth].Lasts <= 0f) continue;
            world.Events.Add(steps[nth].Lasts, () => Take(nth + 1));
            return;
        }
    }

    private static void EachOf(IReadOnlyList<SimEnemy?>? enemies, Action<SimEnemy> act)
    {
        foreach (var enemy in enemies ?? [])
            if (enemy is not null) act(enemy);
    }

    private static void Leave(PhaseBefore phase, SimEnemy enemy)
    {
        enemy.SetTargetable(false);
        if (phase.Leaving == Leaving.Dies) enemy.Defeat();
        else enemy.ShowHealth(LastPointOf(enemy));
    }

    private static void TakeAway(PhaseBefore phase, Boss boss)
    {
        if (boss.Returns is { } place)
        {
            boss.Enemy.ShowHealth(1f);
            boss.Enemy.SetPosition(place);
        }
        else if (phase.Leaving != Leaving.Stays) boss.Enemy.Despawn();
    }

    // For a phase whose actors a stand-in keeps beneath.
    public void Tick()
    {
        foreach (var (enemy, over) in beneath)
            if (over() is { PacketSpawnPending: false } own && !enemy.PacketSpawnPending)
            {
                var place = new Placement(own.Position with { Y = OutOfReach.Position.Y }, own.Rotation);
                if (enemy.Placement() != place) enemy.SetPosition(place);
            }
    }

    private sealed record Boss(SimEnemy Enemy, Placement? Returns = null);

    private List<Boss> BossesOf(PhaseBefore phase, Dictionary<uint, SimEnemy> staying)
    {
        var bosses = phase.Bosses.Select(bnpcBaseId => staying.GetValueOrDefault(bnpcBaseId) ?? StandIn(bnpcBaseId))
            .OfType<SimEnemy>().Select(enemy => new Boss(enemy)).ToList();
        if (phase.Leaving == Leaving.Stays) foreach (var boss in bosses) staying[boss.Enemy.BNpcBaseId] = boss.Enemy;
        if (phase.Beneath is { } over) beneath.AddRange(bosses.Select(boss => (boss.Enemy, over)));
        if (phase.Again is not { } again) return bosses;
        bosses.Add(new Boss(again, again.Placement()));
        again.SetPosition(OutOfReach);
        return bosses;
    }

    private SimEnemy? StandIn(uint bnpcBaseId) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: bnpcBaseId,
        Level: 1,
        EnemyList: EnemyListMode.Never,
        ModelCharaId: UnseenModel,
        Placement: OutOfReach));

    // Half a point over, which the bar's whole points drop.
    private static float LastPointOf(SimEnemy enemy) => enemy.Proxy is { MaxHealth: > 0 and var most } ? 1.5f / most : 1f;

    // Goes on without one that never comes, so `then` always runs.
    private void OnceTheyLand(IReadOnlyList<SimEnemy?> enemies, int looksLeft, Action act)
    {
        if (looksLeft == 0 || !enemies.Any(enemy => enemy is { PacketSpawnPending: true })) act();
        else world.Events.Add(LookEvery, () => OnceTheyLand(enemies, looksLeft - 1, act));
    }
}
