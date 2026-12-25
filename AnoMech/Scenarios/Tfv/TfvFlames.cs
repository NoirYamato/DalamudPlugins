using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// One Flameborn: it walks after whoever hit it first, and its ring grows as it swallows another.
internal sealed class TfvFlame(SimEnemy enemy, Vector2 home)
{
    public SimEnemy Enemy => enemy;
    // Where it came up.
    public Vector2 Home => home;
    public Vector2 At => enemy.Position.Flat();
    public int Size { get; set; } = 1;
    public SimCharacter? Owner { get; set; }
    public SimCharacter? FirstOwner { get; set; }
    public SimTether? Tether { get; set; }
    public float StandsUntil { get; set; } = float.NegativeInfinity;
    public bool Bursts { get; set; }
    public bool IsSwallowed { get; set; }
    public HashSet<TfvPuddle> StandsIn { get; } = [];

    public bool IsUp => !Bursts && !IsSwallowed;

    // What it is about to be, once whatever it has swallowed has gone.
    public int Becomes { get; set; } = 1;

    public float Ring => RingOf(Size);
    public float RingToCome => RingOf(Math.Max(Size, Becomes));

    // UNVERIFIED: the largest's.
    public static float ScaleOf(int size) => (size + 1) / 2f;

    // UNVERIFIED: the largest's.
    public static float RingOf(int size) => size switch { 1 => 4f, 2 => 6.5f, _ => 8f };
}

// Fevered Flame: five Flameborn, each after whoever hits it first. One bursts in a pool of light, over the whole room, and two
// that meet become one.
internal sealed class TfvFlames
{
    // UNVERIFIED: how long before they can be hit they show.
    private const float ComeAfter = 5.0f;
    private const float TargetableAfter = 7.19f;
    private const float WalksAt = 2f, LooksEvery = 0.1f;
    // UNVERIFIED: who it goes for when nobody hits it, and after how long.
    private const float GoesForSomebodyAfter = 10f;
    private const float FuseWithin = 3f, GrowsAfter = 1.9f, SwallowedAfter = 2.1f, StandsAfterAFuse = 2.3f;
    public const int Largest = 3;
    private const float BarAfterThePool = 0.08f, GoneAfterItsBar = 5f;
    // UNVERIFIED: to a tenth.
    private const float TouchesEvery = 0.6f;
    private const float GoesOnInto = 0.8f, GoesOnFor = 0.5f;
    private const float Reach = 20f, RangedReach = 25f;
    // UNVERIFIED: what becomes of one nobody leads into a pool of light. It goes as the fight's last hit lands.
    private const float LeaveAt = 543.3f;

    public static readonly IReadOnlyList<Vector2> Homes = [new(-17f, -12f), new(-17f, 12f), new(17f, -12f), new(17f, 12f), Vector2.Zero];

    private readonly TfvFight fight;
    private readonly List<TfvFlame> all = [];
    private readonly Dictionary<(TfvFlame Flame, SimCharacter Member), float> touched = [];
    private int fuses;
    private float looksAt = float.NegativeInfinity;
    private bool canBeHit;

    public TfvFlames(TfvFight fight)
    {
        this.fight = fight;
        fight.Presses.Pressed += Hear;
    }

    public IReadOnlyList<TfvFlame> Up => [.. all.Where(flame => flame.IsUp)];

    public bool CanBeHit => canBeHit;

    // When the last one began to burst.
    public float LastBurst { get; private set; } = float.NegativeInfinity;

    // Which one a bot would hit now; it does as soon as it can reach it.
    public Func<PartyRole, TfvFlame?>? BotsHit { get; set; }

    public TfvFlame? CameUpAt(Vector2 home) => all.FirstOrDefault(flame => flame.Home == home);

    // The one that came up at `home`, or whatever swallowed it.
    public TfvFlame? From(Vector2 home) => CameUpAt(home) is { } flame ? Now(flame) : null;

    private readonly Dictionary<TfvFlame, TfvFlame> swallowedBy = [];

    private TfvFlame Now(TfvFlame flame) => swallowedBy.TryGetValue(flame, out var by) ? Now(by) : flame;

    public void Play(float bar)
    {
        fight.Bar(bar, () => fight.Grief, ActionId.FeveredFlame);
        fight.Clock.Add(bar + ComeAfter, () =>
        {
            foreach (var home in Homes)
                if (fight.World.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Flameborn, NameId: BNpcNameId.Flameborn, Level: Level, Placement: TfvFight.FacingSouth(home))) is { } enemy)
                    all.Add(new TfvFlame(enemy, home));
        });
        fight.Clock.Add(bar + TargetableAfter, () =>
        {
            canBeHit = true;
            foreach (var flame in all)
            {
                flame.Enemy.SetTargetable(true);
                flame.Enemy.AddStatus(StatusId.VulnerabilityDown);
                flame.Enemy.AddStatus(StatusId.FireDamageUp, statusParam: StacksOfAnOffering);
                flame.Enemy.AddStatus(StatusId.Form, statusParam: Forms.Flameborn(flame.Size));
                flame.Enemy.AddStatus(StatusId.Stoneskin);
            }
        });
        fight.Clock.Add(bar + TargetableAfter + GoesForSomebodyAfter, () =>
        {
            for (var i = 0; i < all.Count; i++)
                if (all[i] is { IsUp: true, Owner: null } alone && fight.OnOrInsteadOf(fight.State.FlamesLeftAloneGoTo[i]) is { } member) GoesAfter(alone, member);
        });
        fight.Clock.Add(LeaveAt, () =>
        {
            canBeHit = false;
            foreach (var flame in Up) flame.Enemy.FadeOut();
        });
    }

    private void Hear(TfvPress press)
    {
        foreach (var flame in Up)
            if (press.Hits(flame.Enemy)) Hits(press.By, flame);
    }

    // The first to hit one has it after it.
    public void Hits(SimCharacter by, TfvFlame flame)
    {
        if (canBeHit && flame is { IsUp: true, Owner: null }) GoesAfter(flame, by);
    }

    public static bool Reaches(PartyRole role, Vector2 from, TfvFlame flame) =>
        Vector2.Distance(from, flame.At) <= (role is PartyRole.MainTank or PartyRole.MeleeDpsA ? Reach : RangedReach) + flame.Enemy.HitboxRadius;

    private void GoesAfter(TfvFlame flame, SimCharacter member)
    {
        flame.Owner = member;
        flame.FirstOwner ??= member;
        flame.Tether = fight.World.Tether(flame.Enemy, member, TetherId.Flameborn);
        flame.Enemy.KeepFacing(member);
    }

    public void Tick()
    {
        if (!canBeHit || all.Count == 0 || fight.Now < looksAt) return;
        looksAt = fight.Now + LooksEvery;
        foreach (var (role, member) in fight.Living.ToList())
            if (fight.World.Party.IsBotDriven(member) && BotsHit?.Invoke(role) is { } flame && Reaches(role, member.Position.Flat(), flame)) Hits(member, flame);
        foreach (var flame in Up) Walks(flame);
        foreach (var flame in Up) InThePools(flame);
        Fuse();
        TouchWhoeverIsNear();
    }

    private void Walks(TfvFlame flame)
    {
        if (flame.Owner is not { } owner) return;
        if (!owner.IsAlive())
        {
            flame.Tether?.Despawn();
            // UNVERIFIED: whom it turns to when its owner falls.
            if (fight.Living.Select(seat => seat.Member).OrderBy(member => Vector2.Distance(member.Position.Flat(), flame.At)).FirstOrDefault() is { } next) GoesAfter(flame, next);
            return;
        }
        var to = owner.Position.Flat();
        if (fight.Now < flame.StandsUntil || Vector2.Distance(to, flame.At) < 0.3f)
        {
            if (flame.Enemy.MoveDestination is not null) flame.Enemy.StopMoving();
            return;
        }
        flame.Enemy.MoveTo(to.OnTheFloor(), WalksAt);
    }

    private void InThePools(TfvFlame flame)
    {
        foreach (var puddle in TfvPuddle.All)
        {
            if (!puddle.Holds(flame.At)) flame.StandsIn.Remove(puddle);
            else if (flame.StandsIn.Add(puddle)) StepsInto(flame, puddle.Colour);
            if (flame.Bursts) return;
        }
    }

    private void StepsInto(TfvFlame flame, TfvColour colour)
    {
        // UNVERIFIED: that darkness makes one grow.
        if (colour == TfvColour.Dark)
        {
            if (flame.Owner is not null) Takes(flame, Math.Min(Largest, flame.Size + 1));
        }
        else if (flame.Size == Largest) Takes(flame, 1);
        else Burst(flame);
    }

    private static void Takes(TfvFlame flame, int size)
    {
        if (size < flame.Size) flame.Becomes = size;
        flame.Size = size;
        flame.Enemy.RemoveStatus(StatusId.Form);
        flame.Enemy.AddStatus(StatusId.Form, statusParam: Forms.Flameborn(size));
        if (Natives.Data.ModelScaleRow(TfvFlame.ScaleOf(size)) is { } row) flame.Enemy.Activate(row);
    }

    private void Burst(TfvFlame flame)
    {
        flame.Bursts = true;
        LastBurst = fight.Now;
        flame.Enemy.Push(flame.Enemy.Rotation, GoesOnInto, GoesOnFor);
        flame.Enemy.SetTargetable(false);
        flame.Enemy.RemoveStatus(StatusId.Form);
        flame.Tether?.Despawn();
        fight.Clock.Add(fight.Now + BarAfterThePool, () => flame.Enemy.Cast(TfvActions.SelfDestruct));
        fight.Clock.Add(fight.Now + BarAfterThePool + GoneAfterItsBar, () => flame.Enemy.FadeOut());
    }

    private void Fuse()
    {
        var up = Up;
        for (var i = 0; i < up.Count; i++)
        for (var j = i + 1; j < up.Count; j++)
        {
            if (!up[i].IsUp || !up[j].IsUp || Vector2.Distance(up[i].At, up[j].At) > FuseWithin) continue;
            var firstKeeps = fight.State.FirstFlameKeeps[fuses++ % fight.State.FirstFlameKeeps.Count];
            var (keeps, goes) = firstKeeps ? (up[i], up[j]) : (up[j], up[i]);
            keeps.Owner ??= goes.Owner;
            Swallow(keeps, goes);
        }
    }

    private void Swallow(TfvFlame keeps, TfvFlame goes)
    {
        goes.IsSwallowed = true;
        swallowedBy[goes] = keeps;
        goes.Enemy.StopMoving();
        goes.Enemy.SetTargetable(false);
        goes.Tether?.Despawn();
        goes.Enemy.Cast(ActionId.Fuse, keeps.Enemy);
        keeps.Becomes = Math.Min(Largest, keeps.Becomes + goes.Becomes);
        keeps.StandsUntil = fight.Now + StandsAfterAFuse;
        keeps.Enemy.StopMoving();
        fight.Clock.Add(fight.Now + GrowsAfter, () =>
        {
            if (!keeps.IsUp) return;
            keeps.Enemy.AddStatus(StatusId.DamageUp, statusParam: 1);
            Takes(keeps, Math.Min(Largest, keeps.Size + goes.Size));
        });
        fight.Clock.Add(fight.Now + SwallowedAfter, () => goes.Enemy.FadeOut());
    }

    private void TouchWhoeverIsNear()
    {
        foreach (var (_, member) in fight.Living.ToList())
        foreach (var near in Up.Where(flame => Vector2.Distance(member.Position.Flat(), flame.At) <= flame.Ring))
        {
            var again = touched.TryGetValue((near, member), out var at);
            if (again && fight.Now < at + TouchesEvery) continue;
            touched[(near, member)] = fight.Now;
            near.Enemy.CastFromHelper(TfvActions.FlameTouch, member, at: near.Enemy.Placement());
            if (!again) fight.Mistakes.Tell([member], TfvActions.FlameTouch.DeathExplanation!);
        }
    }
}
