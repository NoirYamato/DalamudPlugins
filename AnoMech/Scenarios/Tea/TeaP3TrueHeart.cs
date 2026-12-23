using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// Inception's Judgment Crystals and the True Heart. Each marked player drops a crystal where it stands, its 5 y circle
// killing anyone else in it; the crystals lie a while, bleeding whoever stands by them (only shown: no health is played).
// The True Heart shows across from him and walks straight at him, shattering, on its steps, every crystal standing within
// its reach. Each shatter hits everyone, harder the closer; what a player takes from the shatters adds up, and past its
// hit points kills it, a tank living through it on the mitigation that keeps the sum under them. A crystal whose zone
// touches another's as they lie, his hitbox as the heart sets out, or his Sacrament spot as he takes it, is set off on
// its own, harder still and out of the heart's reach. Its fourth shatter stops the heart and turns it gold, and gold it
// flies to where he will stand for Sacrament and gives everyone Enigma Codex; short of four it walks into him and powers
// him up, which makes his Plaints kill. A tank under its invulnerability is spared each of these. UNVERIFIED: that anyone
// else in a dropping crystal dies, that the shatters hit by those lines inside 10 y, and that a crystal set off goes as a
// shattered one does.
public sealed class TeaP3TrueHeart(TeaP3AlexanderPrime fight)
{
    internal const string CaughtInAnotherCrystal =
        "Stood in another player's Judgment Crystal as it dropped: each crystal's circle is its own player's";
    internal const string ShattersAddedUp =
        "The Judgment Crystals' blasts added up past its hit points: each hits harder the nearer it goes off";
    internal const string ShattersAddedUpWithoutMitigation =
        "The Judgment Crystals' blasts added up past its hit points without enough mitigation: each hits harder the nearer it goes off";

    // The param of the heart's Enigma Codex that shows it gold.
    private const int GoldHeartParam = 0x171;

    private sealed class Crystal(Vector3 at, SimCharacter dropper)
    {
        public Vector3 At { get; } = at;
        public SimCharacter Dropper { get; } = dropper;
        public SimEnemy? Enemy { get; set; }
        public SimEventObject? Puddle { get; set; }
        public float BleedsFrom { get; set; } = float.PositiveInfinity;
        public bool SetOff { get; set; }
        public bool Spent { get; set; }
    }

    private readonly List<SimCharacter> marked = [];
    private readonly List<Crystal> crystals = [];
    private readonly Dictionary<SimCharacter, float> taken = [];
    private readonly HashSet<SimCharacter> deadOfTheShatters = [];
    private readonly HashSet<SimCharacter> bleeding = [];
    private bool walking;
    private float walkSetOffAt;
    private int steps;

    public SimEnemy? Heart { get; private set; }

    public IReadOnlyList<SimCharacter> Marked => marked;

    // Where each crystal lies, while it does.
    public IReadOnlyList<Vector3> CrystalsLying => crystals.Where(crystal => crystal.Enemy is not null && !crystal.Spent).Select(crystal => crystal.At).ToList();

    public int Shattered { get; private set; }

    public bool Gold { get; private set; }

    public bool ReachedHim { get; private set; }

    // Where the gold heart flies, once it does.
    public Vector3? FliesTo { get; private set; }

    // What each player has taken from the shatters.
    public float Taken(SimCharacter member) => taken.GetValueOrDefault(member);

    public void Mark(float at, IReadOnlyList<PartyRole> holders, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var member in holders.Select(fight.World.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()))
            {
                member.AttachLockonVfx(P3LockonId.JudgmentCrystal);
                marked.Add(member);
            }
        }, file, line);

    public void Drop(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var reach = SheetRange(P3ActionId.JudgmentCrystalDrop);
            var verdicts = new Verdicts();
            foreach (var dropper in marked.Where(member => member.IsAlive()))
            {
                var spot = dropper.Position with { Y = 0f };
                crystals.Add(new Crystal(spot, dropper));
                fight.CastFromHelper(TeaP3Actions.JudgmentCrystalDrop, spot, new Placement(spot, 0f));
                foreach (var member in fight.World.Party.ActiveMembers()
                             .Where(member => member.IsAlive() && !ReferenceEquals(member, dropper) && TeaParty.Apart(member.Position, spot) <= reach
                                              && !TeaParty.Invulnerable(member)).ToList())
                    verdicts.Kill(member, P3ActionId.JudgmentCrystalDrop, CaughtInAnotherCrystal);
            }
            fight.World.Events.Add(P3Duration.CrystalDropDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    // Across from him, facing the middle, targetable and listed.
    public void Show(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var spot = fight.OnHisSide(new Vector3(0f, 0f, P3Geometry.TrueHeartOut));
            Heart = fight.World.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P3ActorId.TrueHeartBase,
                NameId: P3ActorId.TrueHeartName,
                Level: TeaConstants.Level,
                Targetable: true,
                EnemyList: EnemyListMode.Always,
                Visibility: SpawnVisibility.Visible,
                Placement: new Placement(spot, 0f).Face(Vector3.Zero)));
        }, file, line);

    public void Lay(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            for (var k = 0; k < crystals.Count; k++)
            {
                var crystal = crystals[k];
                crystal.Enemy = fight.World.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: P3ActorId.JudgmentCrystalBase,
                    NameId: P3ActorId.JudgmentCrystalName,
                    Level: TeaConstants.Level,
                    Targetable: false,
                    EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.Visible,
                    Placement: new Placement(crystal.At, 0f)));
                crystal.Puddle = fight.World.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = P3EObjId.CrystalPuddle,
                    Placement = new Placement(crystal.At, 0f),
                    EventId = P3EObjId.DirectorEventId,
                    EntityId = P3EObjId.CrystalPuddlesEntityId + (uint)k,
                    TargetableStatus = P3EObjId.PuddleTargetableStatus,
                    Arg2 = P3EObjId.CrystalPuddleArg2 + ((uint)k << 16),
                });
                crystal.BleedsFrom = fight.World.Events.Elapsed + P3Duration.CrystalBleedsAfter;
            }
        }, file, line);

    // Every crystal lying whose zone touches another's, each of a group as one.
    public void SetOffThoseTouching(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var touching = OnTheGround().Where(crystal => OnTheGround().Any(other => other != crystal
                && TeaParty.Apart(other.At, crystal.At) <= 2f * P3Geometry.CrystalZoneRadius)).ToList();
            foreach (var crystal in touching) SetOff(crystal, taken, file, line);
        }, file, line);

    // Every crystal lying whose zone touches his hitbox standing at `spot`, where he stands now unless given.
    public void SetOffThoseByHim(float at, Vector3? spot = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander) return;
            var from = spot ?? alexander.Position;
            // By his Sacrament spot the shatters long since healed add up only with each other.
            var adds = spot is null ? taken : [];
            foreach (var crystal in OnTheGround().Where(crystal => TeaParty.Apart(crystal.At, from) <= alexander.HitboxRadius + P3Geometry.CrystalZoneRadius).ToList())
                SetOff(crystal, adds, file, line);
        }, file, line);

    // Straight at him, stepping on its own clock, so a late frame doesn't push back the steps after it.
    public void Walk(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || Heart is not { IsActive: true } heart) return;
            walking = true;
            walkSetOffAt = at;
            steps = 0;
            var stop = P3Geometry.InceptionRadius - (fight.Alexander.Enemy?.HitboxRadius ?? 0f) - heart.HitboxRadius;
            heart.MoveTo(fight.OnHisSide(new Vector3(0f, 0f, -stop)), P3Geometry.TrueHeartSpeed);
            NextStep();
        }, file, line);

    public void Fly(float at, Vector3 to, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || !Gold || Heart is not { IsActive: true } heart) return;
            FliesTo = to;
            heart.MoveTo(to, P3Geometry.TrueHeartSpeed);
        }, file, line);

    // Gold, it gives everyone Enigma Codex and falls.
    public void Gift(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || !Gold || Heart is not { IsActive: true } heart) return;
            heart.Cast(TeaP3Actions.TrueHeartsGift);
            fight.World.Events.Add(P3Duration.EnigmaCodexAfterTheGift, () =>
            {
                if (fight.Played) fight.EnigmaCodex();
            }, file, line);
            fight.World.Events.Add(P3Duration.TrueHeartFallsAfterItsGift, () => heart.Defeat(), file, line);
        }, file, line);

    // A later run's: nothing of the last one's crystals or heart holds.
    public void Clear()
    {
        marked.Clear();
        crystals.Clear();
        taken.Clear();
        deadOfTheShatters.Clear();
        bleeding.Clear();
        walking = false;
        Heart = null;
        Shattered = 0;
        Gold = false;
        ReachedHim = false;
        FliesTo = null;
    }

    internal void Tick()
    {
        var now = fight.World.Events.Elapsed;
        var inside = fight.Played
            ? fight.World.Party.ActiveMembers()
                .Where(member => member.IsAlive() && OnTheGround().Any(crystal => now >= crystal.BleedsFrom
                    && TeaParty.Apart(member.Position, crystal.At) <= P3Geometry.CrystalBleedsWithin))
                .ToHashSet()
            : [];
        foreach (var member in bleeding.Where(member => !inside.Contains(member)).ToList())
        {
            bleeding.Remove(member);
            member.RemoveStatus(P3StatusId.Bleeding);
        }
        foreach (var member in inside.Where(bleeding.Add)) member.AddStatus(P3StatusId.Bleeding);
    }

    private IEnumerable<Crystal> OnTheGround() => crystals.Where(crystal => crystal.Enemy is { IsActive: true } && !crystal.SetOff && !crystal.Spent);

    private void NextStep()
    {
        var stepAt = walkSetOffAt + ++steps * P3Duration.TrueHeartStepsEvery;
        fight.World.Events.Add(stepAt - fight.World.Events.Elapsed, Step);
    }

    // Each crystal in reach on a step shatters; the fourth stops it there and turns it gold. Reaching him first, on the
    // last step short of him, it goes into him and powers him up.
    private void Step()
    {
        if (!walking || !fight.Played || Heart is not { IsActive: true } heart) return;
        foreach (var crystal in OnTheGround().Where(crystal => TeaParty.Apart(crystal.At, heart.Position) <= P3Geometry.TrueHeartShattersWithin).ToList())
        {
            Shatter(crystal);
            if (++Shattered < P3Rules.Crystals) continue;
            walking = false;
            heart.StopMoving();
            fight.CastFromHelper(TeaP3Actions.TrueHeartsShatter, at: new Placement(heart.Position, 0f));
            fight.World.Events.Add(P3Duration.TrueHeartGoldAfterItsFourth, TurnGold);
            return;
        }
        if (heart.MoveDestination is { } stop && TeaParty.Apart(heart.Position, stop) > P3Geometry.TrueHeartSpeed * P3Duration.TrueHeartStepsEvery)
        {
            NextStep();
            return;
        }
        walking = false;
        ReachedHim = true;
        heart.FadeOut();
        fight.Alexander.Enemy?.AddStatus(P3StatusId.DamageUp);
        fight.Alexander.Enemy?.AddStatus(P3StatusId.HisVulnerabilityDown);
    }

    private void TurnGold()
    {
        if (!fight.Played || Heart is not { IsActive: true } heart) return;
        Gold = true;
        heart.AddStatus(P3StatusId.EnigmaCodexHeart, statusParam: GoldHeartParam);
    }

    private void Shatter(Crystal crystal)
    {
        crystal.Enemy?.Cast(TeaP3Actions.Tetrashatter);
        Spend(crystal);
        var verdicts = new Verdicts();
        Hits(crystal.At, P3Rules.ShatterAtItsCentre, P3Rules.ShatterLessAYalm, taken, P3ActionId.Tetrashatter, verdicts);
        fight.World.Events.Add(P3Duration.TetrashatterDeathShowsAfter, verdicts.Deal);
        fight.World.Events.Add(P3Duration.TrueHeartVulnerabilityDownAfterAShatter, () =>
        {
            if (Heart is { IsActive: true } heart) heart.AddStatus(P3StatusId.VulnerabilityDown);
        });
    }

    // Out of the heart's reach from now, and spent as its bar ends.
    private void SetOff(Crystal crystal, Dictionary<SimCharacter, float> adds, string file, int line)
    {
        crystal.SetOff = true;
        crystal.Enemy?.Cast(TeaP3Actions.TetrashatterSetOff);
        fight.World.Events.Add(TeaP3Actions.TetrashatterSetOff.ResolvesAfter(), () =>
        {
            fight.Presses.CatchUp();
            Spend(crystal);
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            Hits(crystal.At, P3Rules.SetOffShatterAtItsCentre, P3Rules.SetOffShatterLessAYalm, adds, P3ActionId.TetrashatterSetOff, verdicts);
            fight.World.Events.Add(P3Duration.TetrashatterSetOffDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    private void Hits(Vector3 from, float atItsCentre, float lessAYalm, Dictionary<SimCharacter, float> adds, uint actionId, Verdicts verdicts)
    {
        foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            var sum = adds[member] = adds.GetValueOrDefault(member) + System.MathF.Max(P3Rules.ShatterAtLeast, atItsCentre - lessAYalm * TeaParty.Apart(member.Position, from));
            if (member is not ISimPartyMember { Role: var seat } || TeaParty.Invulnerable(member) || deadOfTheShatters.Contains(member)) continue;
            var hitPoints = P3Rules.HitPoints(seat);
            if (sum < hitPoints) continue;
            if (!seat.IsTank())
            {
                deadOfTheShatters.Add(member);
                verdicts.Kill(member, actionId, ShattersAddedUp);
            }
            else if (TeaParty.ShortOfMitigation(member, 1f - hitPoints / sum, actionId, fight.World.Party))
            {
                deadOfTheShatters.Add(member);
                verdicts.Kill(member, actionId, ShattersAddedUpWithoutMitigation);
            }
        }
    }

    private void Spend(Crystal crystal)
    {
        if (crystal.Spent) return;
        crystal.Spent = true;
        crystal.Puddle?.DirectorEObjMod(P3EObjId.PuddleFades);
        var enemy = crystal.Enemy;
        var puddle = crystal.Puddle;
        fight.World.Events.Add(P3Duration.CrystalFallsAfterItIsSpent, () => enemy?.Defeat());
        fight.World.Events.Add(P3Duration.CrystalPuddleGoneAfter, () => puddle?.Despawn());
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
