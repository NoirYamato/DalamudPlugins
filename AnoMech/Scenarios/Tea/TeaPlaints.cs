using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.Tea;

public enum TeaPlaintKind { HouseArrest, RestrainingOrder, SharedSentence, AggravatedAssault, Defamation }

// One future, recorded for its judgment: a pair (House Arrest, Restraining Order) or a holder (the rest).
public sealed record TeaPlaint(TeaPlaintKind Kind, SimCharacter First, SimCharacter? Second, float JudgedAt);

public static class TeaPlaintIds
{
    public const uint Obloquy = 18528, Severity = 18529, Solidarity = 18530, Surety = 18531;
    public const ushort AggravatedAssault = 1121, SharedSentence = 1122, HouseArrest = 1123, RestrainingOrder = 1124;
    public const ushort MagicVulnerabilityUp = 1138, PhysicalVulnerabilityUp = 695;

    // For a caller that shows the pairs' futures on the players themselves.
    public const ushort HouseArrestTether = 28, RestrainingOrderTether = 29;
}

// Both pair thresholds were measured on pairs that carried the Plaint's tether; on a pair that carries none, as a
// caller that shows the futures elsewhere judges it, they are carried by the shared row alone, UNVERIFIED beyond that.
public static class TeaPlaintRules
{
    // UNVERIFIED: pairs lived up to 3.79 y and died from 5.45 y (another source: lived at 4.93, died at 5.34).
    public const float HouseArrestHoldsWithin = 5.0f;

    // UNVERIFIED: pairs died at 9.37 y and lived from 32.17 y (another source: died at 25.45, lived at 31.25).
    public const float RestrainingOrderHoldsBeyond = 30.0f;

    // UNVERIFIED: a stack of three lived; one of two settles nothing.
    public const int SharedSentenceNeeds = 3;

    // Solidarity's and Obloquy's the same.
    public const float SeverityMagicVulnerability = 3.96f;
    public const float SeverityPhysicalVulnerability = 10.96f;

    // A Plaint's deaths show this long after its hit: Surety's, 0.62 to 0.76 s. UNVERIFIED for Obloquy, Solidarity and
    // Severity, none of whose deaths were seen alone.
    public const float DeathShowsAfter = 0.7f;
}

// Shown only: no status comes from the cast and its damage kills nobody, naming each player its area takes in; TeaPlaints
// decides.
public static class TeaPlaintActions
{
    public static readonly EnemyAction Obloquy = new(TeaPlaintIds.Obloquy) { Effects = [Damage()] };
    public static readonly EnemyAction Severity = new(TeaPlaintIds.Severity) { Effects = [Damage()] };
    public static readonly EnemyAction Solidarity = new(TeaPlaintIds.Solidarity) { Effects = [Damage()] };
    public static readonly EnemyAction Surety = new(TeaPlaintIds.Surety) { Effects = [Damage()] };

    // One a pair, naming its living members alone: the sheet's area takes in everyone.
    public static EnemyAction SuretyOn(TeaPlaint pair) => Surety with
    {
        Area = new AreaSpec { AdjustTargets = (_, hits) => hits.Where(hit => ReferenceEquals(hit, pair.First) || ReferenceEquals(hit, pair.Second)).ToList() },
    };
}

// Judges the Plaints by the fight's rules, from a table of its own. It never tethers anyone and puts no status on anyone
// before a judgment: a caller that shows the futures on the players does so itself and records them here, one that
// shows them elsewhere only records them. The kills are decided at the hit, into the caller's Verdicts, which the caller
// deals TeaPlaintRules.DeathShowsAfter later, so a member dies of what it did at the hit whatever it does after. Each
// Plaint is judged at its own time: an Aggravated Assault holder, judged or still to be, that a Solidarity or an Obloquy
// takes in dies of that second hit as it goes off. UNVERIFIED, each: that a tank under its invulnerability is spared every
// Plaint while its pair partner still dies; that an Aggravated Assault holder dies of a Solidarity or an Obloquy that
// takes it in; that Surety leaves no status; that a pair member dead before the judgment is judged where it fell.
// Of the two such pairs seen, the House Arrest one went otherwise: its living member died of Surety within 4 y of
// where its partner fell.
public sealed class TeaPlaints
{
    public const string CaughtInADefamation = "Stood within 30 y of the defamation as it went off: Plaint of Obloquy hits everyone near its holder";
    public const string SharedSentenceTooFew = "Shared Sentence taken by fewer than three: Plaint of Solidarity must be shared by three";
    public const string AggravatedAssaultHitAgain = "Took a second hit with Aggravated Assault: its holder must stay out of every other Plaint";
    public const string HouseArrestPulledApart = "House Arrest pulled apart: its pair must stay within 5 y of each other";
    public const string RestrainingOrderHeldTooClose = "Restraining Order held too close: its pair must stand 30 y or more apart";

    // One moment computed two ways (a part's start plus a literal, against the time a Plaint was recorded with) can
    // differ by float error: a Plaint due this little past the time asked is judged with it.
    private const float SameMoment = 0.001f;

    private readonly SimWorld world;
    private readonly TeaPresses presses;
    private readonly HelperCast castFromHelper;
    private readonly Func<bool> played;
    private readonly List<TeaPlaint> recorded = [];
    private readonly HashSet<TeaPlaint> judged = [];
    private readonly Dictionary<SimCharacter, float> physicallyVulnerableUntil = [];
    private readonly Dictionary<SimCharacter, float> magicallyVulnerableUntil = [];

    public TeaPlaints(SimWorld world, TeaPresses presses, HelperCast castFromHelper, Func<bool> played)
    {
        this.world = world;
        this.presses = presses;
        this.castFromHelper = castFromHelper;
        this.played = played;
    }

    public IReadOnlyList<TeaPlaint> Recorded => recorded;

    public void Pair(TeaPlaintKind kind, SimCharacter first, SimCharacter second, float judgedAt)
    {
        if (kind is not (TeaPlaintKind.HouseArrest or TeaPlaintKind.RestrainingOrder))
            throw new ArgumentException($"{kind} is no pair's Plaint", nameof(kind));
        recorded.Add(new TeaPlaint(kind, first, second, judgedAt));
    }

    public void Mark(TeaPlaintKind kind, SimCharacter holder, float judgedAt)
    {
        if (kind is not (TeaPlaintKind.SharedSentence or TeaPlaintKind.AggravatedAssault or TeaPlaintKind.Defamation))
            throw new ArgumentException($"{kind} is no holder's Plaint", nameof(kind));
        recorded.Add(new TeaPlaint(kind, holder, null, judgedAt));
    }

    // Every Plaint due by `at` and not yet judged, in one pass: shown, its kills into `verdicts` (first reason wins, in the
    // order defamation, Shared Sentence, Aggravated Assault, House Arrest, Restraining Order), and the vulnerabilities on
    // the living Obloquy, Severity and Solidarity took. `frozenFor` lengthens those: a status put on while time stands
    // still holds until the thaw, then runs its full time.
    public void Judge(float at, Verdicts verdicts, float frozenFor = 0f)
    {
        presses.CatchUp();
        if (!played()) return;
        var due = recorded.Where(plaint => !judged.Contains(plaint) && plaint.JudgedAt <= at + SameMoment).ToList();
        if (due.Count == 0) return;
        judged.UnionWith(due);

        var defamations = Holders(due, TeaPlaintKind.Defamation);
        var sharedSentences = Holders(due, TeaPlaintKind.SharedSentence);
        var assaults = Holders(due, TeaPlaintKind.AggravatedAssault);
        var pairs = due.Where(plaint => plaint.Second is not null).ToList();

        foreach (var holder in defamations) castFromHelper(TeaPlaintActions.Obloquy, holder, holder.Placement());
        foreach (var holder in sharedSentences) castFromHelper(TeaPlaintActions.Solidarity, holder);
        foreach (var holder in assaults) castFromHelper(TeaPlaintActions.Severity, holder);
        foreach (var pair in pairs)
            if (new[] { pair.First, pair.Second! }.FirstOrDefault(member => member.IsAlive()) is { } alive)
                castFromHelper(TeaPlaintActions.SuretyOn(pair), alive, alive.Placement());

        var obloquyReach = SheetRange(TeaPlaintIds.Obloquy);
        var solidarityReach = SheetRange(TeaPlaintIds.Solidarity);
        var living = world.Party.ActiveMembers().ToList();
        var killed = new HashSet<SimCharacter>();
        void Kill(SimCharacter member, uint actionId, string why)
        {
            if (TeaParty.Invulnerable(member)) return;
            killed.Add(member);
            verdicts.Kill(member, actionId, why);
        }

        foreach (var holder in defamations)
            foreach (var member in living.Where(member => member != holder && TeaParty.Apart(member.Position, holder.Position) <= obloquyReach))
                Kill(member, TeaPlaintIds.Obloquy, CaughtInADefamation);

        var takenIn = new List<SimCharacter>();
        foreach (var holder in sharedSentences)
        {
            var inIt = living.Where(member => TeaParty.Apart(member.Position, holder.Position) <= solidarityReach).ToList();
            takenIn.AddRange(inIt);
            if (inIt.Count >= TeaPlaintRules.SharedSentenceNeeds) continue;
            foreach (var member in inIt) Kill(member, TeaPlaintIds.Solidarity, SharedSentenceTooFew);
        }

        var assaultsAtRisk = assaults.Concat(Holders(recorded.Where(plaint => !judged.Contains(plaint)), TeaPlaintKind.AggravatedAssault)).ToList();
        foreach (var holder in assaultsAtRisk)
        {
            if (sharedSentences.Any(other => TeaParty.Apart(holder.Position, other.Position) <= solidarityReach))
                Kill(holder, TeaPlaintIds.Solidarity, AggravatedAssaultHitAgain);
            else if (defamations.Any(other => TeaParty.Apart(holder.Position, other.Position) <= obloquyReach))
                Kill(holder, TeaPlaintIds.Obloquy, AggravatedAssaultHitAgain);
        }

        foreach (var pair in pairs.Where(pair => pair.Kind == TeaPlaintKind.HouseArrest))
            if (TeaParty.Apart(pair.First.Position, pair.Second!.Position) > TeaPlaintRules.HouseArrestHoldsWithin)
                KillThePair(pair, HouseArrestPulledApart);
        foreach (var pair in pairs.Where(pair => pair.Kind == TeaPlaintKind.RestrainingOrder))
            if (TeaParty.Apart(pair.First.Position, pair.Second!.Position) < TeaPlaintRules.RestrainingOrderHoldsBeyond)
                KillThePair(pair, RestrainingOrderHeldTooClose);

        void KillThePair(TeaPlaint pair, string why)
        {
            foreach (var member in new[] { pair.First, pair.Second! }.Where(member => member.IsAlive())) Kill(member, TeaPlaintIds.Surety, why);
        }

        foreach (var member in defamations.Concat(assaults).Concat(takenIn).Distinct().Where(member => !killed.Contains(member)))
        {
            Vulnerable(member, TeaPlaintIds.PhysicalVulnerabilityUp, TeaPlaintRules.SeverityPhysicalVulnerability + frozenFor, physicallyVulnerableUntil);
            Vulnerable(member, TeaPlaintIds.MagicVulnerabilityUp, TeaPlaintRules.SeverityMagicVulnerability + frozenFor, magicallyVulnerableUntil);
        }

        void Vulnerable(SimCharacter member, ushort status, float seconds, Dictionary<SimCharacter, float> until)
        {
            member.AddStatus(status, seconds);
            until[member] = Math.Max(until.GetValueOrDefault(member, float.NegativeInfinity), at + seconds);
        }
    }

    // From the table: a status that runs out is gone before anything scheduled at its end can see it.
    public float PhysicallyVulnerableUntil(SimCharacter member) => physicallyVulnerableUntil.GetValueOrDefault(member, float.NegativeInfinity);

    public float MagicallyVulnerableUntil(SimCharacter member) => magicallyVulnerableUntil.GetValueOrDefault(member, float.NegativeInfinity);

    public void Clear()
    {
        recorded.Clear();
        judged.Clear();
        physicallyVulnerableUntil.Clear();
        magicallyVulnerableUntil.Clear();
    }

    // A holder dead by its judgment has no Plaint.
    private static List<SimCharacter> Holders(IEnumerable<TeaPlaint> due, TeaPlaintKind kind)
        => due.Where(plaint => plaint.Kind == kind && plaint.First.IsAlive()).Select(plaint => plaint.First).ToList();

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
