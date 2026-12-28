using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// What every piece of the fight plays on: the run's world and clock, both bosses, and what the pieces read of each other.
internal sealed class TfvFight
{
    private const float BarsHoldHim = 1.1f;
    // Forty offerings are eight stacks of each.
    private static readonly ushort[] GriefsOfferings = [StatusId.DarkDamageUp, StatusId.PhysicalDamageUp, StatusId.FireDamageUp, StatusId.HpBoost];
    private static readonly ushort[] EatersOfferings = [StatusId.HpBoost, StatusId.LightDamageUp];
    private const float TakenUpAfter = 0.3f;

    public SimWorld World { get; }
    public PhaseClock Clock { get; }
    public TfvState State { get; }
    public Mistakes Mistakes { get; }
    public SimEnemy? Grief { get; }
    // There a few frames after Grief: what plays later has to ask for it then.
    public SimEnemy? Eater { get; private set; }

    public TfvVengeance Vengeance { get; }
    public TfvBinds Binds { get; }
    public TfvBlaze Blaze { get; }
    public TfvBounds Bounds { get; }
    public TfvRings Rings { get; }
    public TfvTowers Towers { get; }
    public TfvCombos Combos { get; }
    public TfvChains Chains { get; }
    public TfvSpinelash Spinelash { get; }
    public TfvShackles Shackles { get; }
    public TfvGaol Gaol { get; }
    public TfvLashings Lashings { get; }
    public TfvEruptions Eruptions { get; }
    public TfvCrime Crime { get; }
    public TfvDrain Drain { get; }
    public TfvFlames Flames { get; }
    public TfvPresses Presses { get; }
    // The strat's, when bots play.
    public TfvWalker? Walker { get; set; }
    private readonly TfvSwings swings;
    private readonly TfvHealth health;

    public TfvFight(SimWorld world, PhaseClock clock, TfvState state)
    {
        World = world;
        Clock = clock;
        State = state;
        Mistakes = new Mistakes(world, StatusId.DamageDown, TfvActions.DamageDownLasts);
        Grief = Spawn(BNpcBaseId.EminentGrief, BNpcNameId.EminentGrief, Geometry.Grief, targetable: false, GriefsOfferings);
        // A part names its boss by an entity id, which Grief has once the client has made him.
        Warps.OnceThere(world, Grief, () =>
        {
            Eater = Spawn(BNpcBaseId.DevouredEater, BNpcNameId.DevouredEater, Geometry.Eater, targetable: true, EatersOfferings, partOf: Grief);
            // The fight begins, for whoever follows it, as Grief can be targeted, and the Eater has to be there by then.
            Warps.OnceThere(world, Eater, () => Grief?.SetTargetable(true));
        });
        Vengeance = new TfvVengeance(world);
        Binds = new TfvBinds(world);
        Blaze = new TfvBlaze(this);
        Bounds = new TfvBounds(this);
        Rings = new TfvRings(this);
        Towers = new TfvTowers(this);
        Combos = new TfvCombos(this);
        Chains = new TfvChains(this);
        Spinelash = new TfvSpinelash(this);
        _ = new HeardInvulnerabilities(world);
        Presses = new TfvPresses(world);
        Presses.Pressed += TellAWrongColour;
        Shackles = new TfvShackles(this);
        Gaol = new TfvGaol(this);
        Lashings = new TfvLashings(this);
        Eruptions = new TfvEruptions(this);
        Crime = new TfvCrime(this);
        Drain = new TfvDrain(this);
        Flames = new TfvFlames(this);
        swings = new TfvSwings(this);
        health = new TfvHealth(this);
        swings.Play();
    }

    public void Tick(float delta)
    {
        Presses.Tick();
        Vengeance.Tick();
        Bounds.Tick();
        Towers.Tick();
        Combos.Tick();
        Spinelash.Tick();
        Gaol.Tick(delta);
        Shackles.Tick();
        Crime.Tick();
        Flames.Tick();
        Binds.Tick();
        health.Tick();
        Walker?.Tick();
        Mistakes.Tick();
    }

    // Hits that leave no Damage Down on whoever lives through them.
    private static readonly HashSet<uint> LeaveNoDamageDown = [ActionId.FirePuddle, ActionId.BoundsIcicle];

    public void Hear(ActionResolved resolved)
    {
        Lashings.Hear(resolved);
        Crime.Hear(resolved);
        if (LeaveNoDamageDown.Contains(resolved.Action.ActionId) && resolved.Hits.Except(resolved.Killed).ToList() is { Count: > 0 } living)
            Mistakes.Tell(living, resolved.Action.DeathExplanation!);
    }

    public void Hear(StatusAdded added)
    {
        Mistakes.Hear(added);
        Combos.Hear(added);
    }

    public void Hear(StatusLost lost)
    {
        Vengeance.Hear(lost);
        TfvCrime.Hear(lost);
    }

    public void Hear(TetherEnded ended) => Chains.Hear(ended);

    // Whether a member can't, or must not, take a step.
    public bool Holds(SimCharacter member) => Binds.Holds(member) || Combos.Condemns(member);

    private SimEnemy? Spawn(uint baseId, uint nameId, Vector2 stands, bool targetable, ushort[] offerings, SimEnemy? partOf = null) => World.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId,
        Level: Level, Targetable: targetable, Placement: FacingSouth(stands),
        Statuses: [.. offerings.Select(status => new SpawnStatus(status, StacksOfAnOffering)), new SpawnStatus(StatusId.Nameless)],
        PartOf: partOf?.EntityId ?? 0));

    // `act` in a run's later start, for what the fight so far has left: once it has begun for whoever follows it, who hears
    // nothing that was sent before.
    public void OnceTakenUp(Action act) => Warps.OnceThere(World, Grief, () => Warps.OnceThere(World, Eater, () => World.Events.Add(TakenUpAfter, act)));

    public static Placement FacingSouth(Vector2 at) => new(at.OnTheFloor(), 0f);

    public float Now => Clock.Now;

    public IEnumerable<PartyRole> Seats => World.Party.Seats.Roles;

    public IEnumerable<(PartyRole Role, SimCharacter Member)> Living =>
        Seats.Select(role => (role, World.Party.Living(role))).Where(seat => seat.Item2 is not null).Select(seat => (seat.role, seat.Item2!));

    public SimCharacter? Tank => World.Party.FirstLiving([PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer]);

    // A seat, or whoever still stands in its place.
    public SimCharacter? OnOrInsteadOf(PartyRole role) => World.Party.Living(role) ?? Living.Select(seat => seat.Member).FirstOrDefault();

    // Unholy Darkness, over the whole room.
    public void Unholy(float bar, uint barId, EnemyAction hits)
    {
        Bar(bar, () => Eater, barId);
        Clock.Add(bar, () => Eater?.CastFromHelper(hits, at: FacingSouth(Vector2.Zero)));
    }

    private const float TellsAgainAfter = 8f;
    private float toldAt = float.NegativeInfinity;

    // Each boss takes damage from one colour only, and nothing on the screen says so but the numbers.
    private void TellAWrongColour(TfvPress press)
    {
        if (Now < toldAt + TellsAgainAfter || TfvVengeance.ColourOf(press.By) is not { } colour) return;
        var (at, needs) = press.Hits(Grief) ? ("Eminent Grief", TfvColour.Light) : press.Hits(Eater) ? ("Devoured Eater", TfvColour.Dark) : (null, colour);
        if (at is null || colour == needs) return;
        toldAt = Now;
        World.Announce($"{at} takes no damage from {colour} Vengeance; step into a pool of {needs.ToString().ToLowerInvariant()}.");
    }

    // The one its colour can't hurt, and the Flameborn, which go after whoever hits them.
    public bool LeavesAlone(SimCharacter member, SimEnemy enemy)
        => TfvVengeance.ColourOf(member) is { } colour && (enemy == Grief && colour != TfvColour.Light || enemy == Eater && colour != TfvColour.Dark)
           || Flames.Up.Any(flame => flame.Enemy == enemy);

    public static bool IsSupport(PartyRole role) => role is PartyRole.MainTank or PartyRole.RegenHealer;

    public void Bar(float at, Func<SimEnemy?> boss, uint actionId) => Clock.Add(at, () => boss()?.Cast(actionId, animationLock: BarsHoldHim));

    public void HitEveryone(EnemyAction action, Vector2 from) => Grief?.CastFromHelper(action, at: FacingSouth(from));
}
