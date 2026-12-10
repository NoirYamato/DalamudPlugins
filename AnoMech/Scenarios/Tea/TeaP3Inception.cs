using System;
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

// Inception after the True Heart: Brute Justice's Flarethrowers, the Plaints dealt with Inception and judged before
// Sacrament, Sacrament's cross from where he stands, Cruise Chaser's Alpha Swords from the middle and Super Jump. Each cone
// goes at its boss's closest living player it has not yet fired at, turned to it as it goes out. A Flarethrower burns
// everyone it covers, and a second fire on a player still burnt kills it; an Alpha Sword is its one player's, who dies of it
// still burnt or struck; Super Jump lands on the player farthest from Brute Justice as its bar ends, a tank buster on one
// still struck, killing everyone else within 10 y. A True Heart that reached him makes Severity and Solidarity kill. A tank
// under its invulnerability is spared each of these but Super Jump's landing on others, a throw it stops none of.
// UNVERIFIED, each: that anyone else in an Alpha Sword dies, that the landing kills the others near it, and that a heart's
// power kills whoever its Plaints take.
public sealed class TeaP3Inception(TeaP3AlexanderPrime fight)
{
    internal const string BurntTwice =
        "Took a Flarethrower still burnt from another: a second fire on Fire Resistance Down II kills";
    internal const string CaughtInAnotherAlphaSword =
        "Caught in an Alpha Sword aimed at someone else: Cruise Chaser's cleaves are each one player's to take";
    internal const string AlphaSwordOnAVulnerable =
        "Took an Alpha Sword still burnt or struck: its player must carry neither Fire Resistance Down II nor Physical Vulnerability Up";
    internal const string CaughtInSacrament =
        "Stood in Sacrament: it is a cross from where Alexander Prime stands, 16 y wide along his facing and across it";
    internal const string StoodWhereHeLanded =
        "Stood within 10 y of where Brute Justice landed: Super Jump's landing is its farthest player's alone";
    internal const string NonTankUnderAStruckJump =
        "Took Super Jump with Physical Vulnerability Up without being a tank: on a struck player its landing is a tank buster";
    internal const string StruckJumpWithoutMitigation =
        "Took Super Jump with Physical Vulnerability Up without enough mitigation: on a struck player its landing needs a tank's cooldown";
    internal const string PoweredUpPlaint =
        "Taken by a Plaint of Alexander Prime powered up: a True Heart that reaches him makes Severity and Solidarity kill";

    private readonly HashSet<SimCharacter> burnt = [];
    private readonly HashSet<SimCharacter> slashed = [];
    private readonly Dictionary<SimCharacter, float> burntUntil = [];
    private readonly Dictionary<SimCharacter, float> struckUntil = [];
    private readonly List<(SimCharacter Member, ushort Status)> shown = [];
    private SimTether? restrainingOrder;

    public IReadOnlyCollection<SimCharacter> Burnt => burnt;
    public IReadOnlyCollection<SimCharacter> Slashed => slashed;

    // Super Jump's pick as its bar ended, and where it landed.
    public SimCharacter? SuperJumpsTarget { get; private set; }
    public Vector3? BruteJusticeLandedOn { get; private set; }

    public void Flarethrower(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at - P3Duration.RobotTurnsAheadOfACone, () =>
        {
            if (fight.Played && NextBait(fight.BruteJusticesCone, burnt) is { } bait) TeaP3AlexanderPrime.Turn(fight.BruteJustice, bait.Position);
        }, file, line);
        fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played || NextBait(fight.BruteJusticesCone, burnt) is not { } bait
                || fight.BruteJusticesCone.Fire(TeaP3Actions.Flarethrower, bait.Position) is not { } shot) return;
            burnt.Add(bait);
            var verdicts = new Verdicts();
            foreach (var member in Living().Where(member => shot.Covers(member.Position)).ToList())
            {
                if (TeaParty.Invulnerable(member)) continue;
                if (StillBurnt(member, at) || fight.Plaints.MagicallyVulnerableUntil(member) > at)
                {
                    verdicts.Kill(member, P3ActionId.Flarethrower, BurntTwice);
                    continue;
                }
                member.AddStatus(P3StatusId.FireResistanceDownII, P3Duration.FlarethrowerFireResistanceDown);
                burntUntil[member] = at + P3Duration.FlarethrowerFireResistanceDown;
            }
            fight.World.Events.Add(P3Duration.FlarethrowerDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    // Restraining Order on a tank and a damage dealer, tethered from the damage dealer, Shared Sentence on one damage
    // dealer and Aggravated Assault on the other two, shown with no timer and recorded for `judgedAt`.
    public void Deal(float at, PartyRole restrainingOrderTank, PartyRole restrainingOrderDps, PartyRole sharedSentence,
        IReadOnlyList<PartyRole> aggravatedAssaults, float judgedAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var tank = Living(restrainingOrderTank);
            var dps = Living(restrainingOrderDps);
            if (tank is not null) Show(tank, TeaPlaintIds.RestrainingOrder);
            if (dps is not null) Show(dps, TeaPlaintIds.RestrainingOrder);
            if (tank is not null && dps is not null)
            {
                fight.Plaints.Pair(TeaPlaintKind.RestrainingOrder, dps, tank, judgedAt);
                restrainingOrder = fight.World.Tether(dps, tank, TeaPlaintIds.RestrainingOrderTether);
            }
            if (Living(sharedSentence) is { } sentenced)
            {
                Show(sentenced, TeaPlaintIds.SharedSentence);
                fight.Plaints.Mark(TeaPlaintKind.SharedSentence, sentenced, judgedAt);
            }
            foreach (var assaulted in aggravatedAssaults.Select(Living).OfType<SimCharacter>())
            {
                Show(assaulted, TeaPlaintIds.AggravatedAssault);
                fight.Plaints.Mark(TeaPlaintKind.AggravatedAssault, assaulted, judgedAt);
            }
        }, file, line);

    // The futures leave the players a moment before they are judged.
    public void TheFuturesComeOff(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var (member, status) in shown) member.RemoveStatus(status);
            shown.Clear();
            restrainingOrder?.Despawn();
            restrainingOrder = null;
        }, file, line);

    // Surety, Solidarity and Severity, as TeaPlaints judges them, but that with the True Heart in him Severity's holders
    // and everyone Solidarity takes die of them.
    public void Judge(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            if (fight.TrueHeart.ReachedHim) KillWhomTheHeartsPowerTakes(at, verdicts);
            fight.Plaints.Judge(at, verdicts);
            fight.World.Events.Add(TeaPlaintRules.DeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    // His cross, from where he stands along his facing and across it.
    public void Sacrament(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            alexander.Cast(TeaP3Actions.Sacrament);
            var verdicts = new Verdicts();
            foreach (var member in fight.World.Party.Find.InsideCross(alexander.Placement(), P3Geometry.SacramentHalfWidth, P3Geometry.SacramentHalfLength)
                         .Where(member => member.IsAlive() && !TeaParty.Invulnerable(member)).ToList())
                verdicts.Kill(member, P3ActionId.Sacrament, CaughtInSacrament);
            fight.World.Events.Add(P3Duration.SacramentDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    public void AlphaSword(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at - P3Duration.RobotTurnsAheadOfACone, () =>
        {
            if (fight.Played && NextBait(fight.CruiseChasersCone, slashed) is { } bait) TeaP3AlexanderPrime.Turn(fight.CruiseChaser, bait.Position);
        }, file, line);
        fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played || NextBait(fight.CruiseChasersCone, slashed) is not { } bait
                || fight.CruiseChasersCone.Fire(TeaP3Actions.AlphaSword, bait.Position) is not { } shot) return;
            slashed.Add(bait);
            var verdicts = new Verdicts();
            foreach (var member in Living().Where(member => shot.Covers(member.Position) && !TeaParty.Invulnerable(member)).ToList())
            {
                if (member != bait) verdicts.Kill(member, P3ActionId.AlphaSword, CaughtInAnotherAlphaSword);
                else if (StillBurnt(member, at) || Struck(member, at)) verdicts.Kill(member, P3ActionId.AlphaSword, AlphaSwordOnAVulnerable);
            }
            if (!TeaParty.Invulnerable(bait) && !StillBurnt(bait, at) && !Struck(bait, at))
            {
                bait.AddStatus(P3StatusId.PhysicalVulnerabilityUp, P3Duration.AlphaSwordVulnerability);
                bait.AddStatus(P3StatusId.MagicVulnerabilityUp, P3Duration.AlphaSwordVulnerability);
                struckUntil[bait] = at + P3Duration.AlphaSwordVulnerability;
            }
            fight.World.Events.Add(P3Duration.AlphaSwordDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    // Its bar, cast at nobody; as it ends he picks his farthest living player, and he lands where that one stands then, or
    // on the farthest living one if it has died.
    public void SuperJump(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(castAt, () =>
        {
            if (!fight.Played || fight.BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(TeaP3Actions.SuperJump);
            var landsAt = castAt + TeaP3Actions.SuperJump.ReleasesAfter() + P3Duration.SuperJumpLandsAfterItsBar;
            fight.At(castAt + TeaP3Actions.SuperJump.ResolvesAfter(), () =>
            {
                if (fight.Played) SuperJumpsTarget = Farthest();
            }, file, line);
            fight.At(landsAt - P3Duration.RobotTurnsAheadOfACone, () =>
            {
                if (fight.Played && WhomHeLandsOn() is { } target) TeaP3AlexanderPrime.Turn(fight.BruteJustice, target.Position);
            }, file, line);
            fight.At(landsAt, () => Land(landsAt, file, line), file, line);
        }, file, line);

    // A later run's: nothing of the last one's Inception holds.
    public void Clear()
    {
        burnt.Clear();
        slashed.Clear();
        burntUntil.Clear();
        struckUntil.Clear();
        shown.Clear();
        restrainingOrder = null;
        SuperJumpsTarget = null;
        BruteJusticeLandedOn = null;
    }

    private void Land(float at, string file, int line)
    {
        fight.Presses.CatchUp();
        if (!fight.Played || fight.BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive() || WhomHeLandsOn() is not { } target) return;
        SuperJumpsTarget = target;
        var spot = target.Position with { Y = 0f };
        TeaP3AlexanderPrime.Turn(fight.BruteJustice, spot);
        bruteJustice.Cast(TeaP3Actions.SuperJumpLanding, spot);
        var reach = SheetRange(P3ActionId.SuperJumpLanding);
        var verdicts = new Verdicts();
        foreach (var member in Living().Where(member => !ReferenceEquals(member, target) && TeaParty.Apart(member.Position, spot) <= reach).ToList())
            verdicts.Kill(member, P3ActionId.SuperJumpLanding, StoodWhereHeLanded);
        if (Struck(target, at) && !TeaParty.Invulnerable(target))
        {
            if (!TeaParty.OnATankSeat(target)) verdicts.Kill(target, P3ActionId.SuperJumpLanding, NonTankUnderAStruckJump);
            else if (TeaParty.ShortOfMitigation(target, P3Rules.SuperJumpOnAStruckMitigation, P3ActionId.SuperJumpLanding, fight.World.Party))
                verdicts.Kill(target, P3ActionId.SuperJumpLanding, StruckJumpWithoutMitigation);
        }
        fight.World.Events.Add(P3Duration.SuperJumpDeathShowsAfter, verdicts.Deal, file, line);
        fight.BruteJustice.Stand(new Placement(spot, bruteJustice.Rotation));
        BruteJusticeLandedOn = spot;
    }

    private SimCharacter? WhomHeLandsOn() => SuperJumpsTarget is { } picked && picked.IsAlive() ? picked : Farthest();

    private SimCharacter? Farthest() => fight.World.Party.Find.Farest(fight.BruteJustice.Position());

    private void KillWhomTheHeartsPowerTakes(float at, Verdicts verdicts)
    {
        var due = fight.Plaints.Recorded.Where(plaint => plaint.JudgedAt <= at + 0.001f && plaint.First.IsAlive()).ToList();
        var reach = SheetRange(TeaPlaintIds.Solidarity);
        foreach (var plaint in due.Where(plaint => plaint.Kind == TeaPlaintKind.AggravatedAssault))
            if (!TeaParty.Invulnerable(plaint.First)) verdicts.Kill(plaint.First, TeaPlaintIds.Severity, PoweredUpPlaint);
        foreach (var plaint in due.Where(plaint => plaint.Kind == TeaPlaintKind.SharedSentence))
            foreach (var member in Living().Where(member => TeaParty.Apart(member.Position, plaint.First.Position) <= reach && !TeaParty.Invulnerable(member)))
                verdicts.Kill(member, TeaPlaintIds.Solidarity, PoweredUpPlaint);
    }

    // The living member closest to the boss that its cones have not yet gone at.
    private static SimCharacter? NextBait(TeaBossCone cone, HashSet<SimCharacter> firedAt)
        => cone.ClosestN(PerRole.All.Length).FirstOrDefault(member => !firedAt.Contains(member));

    private bool StillBurnt(SimCharacter member, float at) => burntUntil.GetValueOrDefault(member, float.NegativeInfinity) > at;

    // Struck by an Alpha Sword or a Plaint, whose Physical Vulnerability Up still holds.
    private bool Struck(SimCharacter member, float at)
        => struckUntil.GetValueOrDefault(member, float.NegativeInfinity) > at || fight.Plaints.PhysicallyVulnerableUntil(member) > at;

    private IEnumerable<SimCharacter> Living() => fight.World.Party.ActiveMembers().Where(member => member.IsAlive());

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    private void Show(SimCharacter member, ushort status)
    {
        member.AddStatus(status);
        shown.Add((member, status));
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
