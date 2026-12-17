using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

public enum TeaP3StasisDebuff { HouseArrest, RestrainingOrder, AggravatedAssault, Nothing }

// Temporal Stasis: each pair's future shown on its two players, time standing still with everyone in it, the Plaints
// judged while it does, and Brute Justice's and Cruise Chaser's cones fired at whoever stands closest to them. Each cone
// goes at its boss's closest living player it has not yet fired at, turned to it as it goes out, and leaves what it leaves
// on everyone it covers; it kills only whom a cone or Severity has already hit, so a player stepped into another's cone is
// hit, not killed, and dies of the next cone that covers it. Nobody can step anywhere once time stands still. What a cone
// or a Plaint leaves holds until the thaw and runs its full time from then. UNVERIFIED, each: that a cone spares a tank
// under its invulnerability, TEA's rule for a hit nobody was seen to take so; that a player one cone hit dies of another of
// either kind, upstream's rule; and that a cone spares whom it catches unhit (most such lived, not all).
public sealed class TeaP3Stasis(TeaP3AlexanderPrime fight)
{
    internal const string ConeOnAVulnerable =
        "Took a second hit in Temporal Stasis: a player a cone or Plaint of Severity has hit can take nothing more";

    private readonly HashSet<SimCharacter> slashed = [];
    private readonly HashSet<SimCharacter> burnt = [];
    private readonly Dictionary<SimCharacter, float> hitUntil = [];
    private readonly List<(SimCharacter Member, ushort Status)> shown = [];
    private readonly List<SimTether> tethers = [];

    // On the run's clock: when time stands still, and when it moves again.
    public float FreezesAt { get; private set; } = float.PositiveInfinity;
    public float ThawsAt { get; private set; } = float.PositiveInfinity;

    public bool TimeStandsStill(float at) => at >= FreezesAt && at < ThawsAt;

    public IReadOnlyCollection<SimCharacter> Slashed => slashed;
    public IReadOnlyCollection<SimCharacter> Burnt => burnt;

    // Each pair's future on its two players, as the fight shows them, with no timer: House Arrest and Restraining Order
    // tethered between their two, Aggravated Assault on each of its holders. All are recorded for `judgedAt`.
    public void Deal(float at, IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff> debuffs, float judgedAt,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var party = fight.World.Party;
            List<SimCharacter> Holders(TeaP3StasisDebuff debuff)
                => PerRole.All.Where(seat => debuffs.GetValueOrDefault(seat, TeaP3StasisDebuff.Nothing) == debuff)
                              .Select(party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();
            void Pair(TeaP3StasisDebuff debuff, TeaPlaintKind kind, ushort status, ushort tetherId)
            {
                var pair = Holders(debuff);
                foreach (var member in pair) Show(member, status);
                if (pair.Count < 2) return;
                fight.Plaints.Pair(kind, pair[0], pair[1], judgedAt);
                tethers.Add(fight.World.Tether(pair[0], pair[1], tetherId));
            }

            Pair(TeaP3StasisDebuff.HouseArrest, TeaPlaintKind.HouseArrest, TeaPlaintIds.HouseArrest, TeaPlaintIds.HouseArrestTether);
            Pair(TeaP3StasisDebuff.RestrainingOrder, TeaPlaintKind.RestrainingOrder, TeaPlaintIds.RestrainingOrder,
                TeaPlaintIds.RestrainingOrderTether);
            foreach (var holder in Holders(TeaP3StasisDebuff.AggravatedAssault))
            {
                Show(holder, TeaPlaintIds.AggravatedAssault);
                fight.Plaints.Mark(TeaPlaintKind.AggravatedAssault, holder, judgedAt);
            }
        }, file, line);

    // As Temporal Stasis goes out, a little before time stands still. UNVERIFIED: the weather turns with the track.
    public void TheWeatherAndTheTrackTurn(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            fight.World.Map.SetWeather(WeatherWhileTimeStandsStill);
            fight.World.SwitchBgm(P3Bgm.WhileTimeStandsStill);
        }, file, line);

    // Everyone living freezes where they stand, and stays so `frozenFor`: neither a bot nor the player can move or act.
    // Two arena pieces turn with the freeze, and at the thaw they, the weather and the track turn back.
    public void Freeze(float at, float frozenFor, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        FreezesAt = at;
        ThawsAt = at + frozenFor;
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive()))
            {
                member.StopMoving();
                member.AddStatus(P3StatusId.TemporalDisplacement, frozenFor);
            }
            fight.World.Map.AddEffect(P3MapEffect.FrozenSlot1, P3MapEffect.StasisSlot1);
            fight.World.Map.AddEffect(P3MapEffect.FrozenSlot2, P3MapEffect.StasisSlot2);
        }, file, line);
        fight.At(ThawsAt, () =>
        {
            foreach (var member in fight.World.Party.ActiveMembers()) member.RemoveStatus(P3StatusId.TemporalDisplacement);
            if (!fight.Played) return;
            fight.World.Map.SetWeather(TeaConstants.Weather.BeyondTime);
            fight.World.SwitchBgm(P3Bgm.FromTheThaw);
            fight.World.Map.AddEffect(P3MapEffect.ThawSlot1, P3MapEffect.StasisSlot1);
            fight.World.Map.AddEffect(P3MapEffect.ThawSlot2, P3MapEffect.StasisSlot2);
        }, file, line);
    }

    // Surety and Severity, while time stands still: the futures come off the players with the judgment, and what Severity
    // leaves holds until the thaw.
    public void Judge(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            var verdicts = new Verdicts();
            fight.Plaints.Judge(at, verdicts, frozenFor: Math.Max(0f, ThawsAt - at));
            fight.World.Events.Add(TeaPlaintRules.DeathShowsAfter, verdicts.Deal, file, line);
            foreach (var (member, status) in shown) member.RemoveStatus(status);
            shown.Clear();
            foreach (var tether in tethers) tether.Despawn();
            tethers.Clear();
        }, file, line);

    public void AlphaSword(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Cone(at, fight.CruiseChaser, fight.CruiseChasersCone, slashed, TeaP3Actions.AlphaSword, P3ActionId.AlphaSword,
            P3Duration.AlphaSwordDeathShowsAfter, hit =>
            {
                Lasts(hit, P3StatusId.PhysicalVulnerabilityUp, P3Duration.AlphaSwordVulnerability, at);
                Lasts(hit, P3StatusId.MagicVulnerabilityUp, P3Duration.AlphaSwordVulnerability, at);
            }, file, line);

    public void Flarethrower(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Cone(at, fight.BruteJustice, fight.BruteJusticesCone, burnt, TeaP3Actions.Flarethrower, P3ActionId.Flarethrower,
            P3Duration.FlarethrowerDeathShowsAfter,
            hit => Lasts(hit, P3StatusId.FireResistanceDownII, P3Duration.FlarethrowerFireResistanceDown, at), file, line);

    // A later run's: nothing of the last one's stasis holds.
    public void Clear()
    {
        slashed.Clear();
        burnt.Clear();
        hitUntil.Clear();
        shown.Clear();
        tethers.Clear();
    }

    private void Cone(float at, TeaBoss boss, TeaBossCone cone, HashSet<SimCharacter> firedAt, EnemyAction action, uint actionId,
        float deathShowsAfter, Action<SimCharacter> leavesOn, string file, int line)
    {
        fight.At(at - P3Duration.RobotTurnsAheadOfACone, () =>
        {
            if (fight.Played && NextBait(cone, firedAt) is { } bait) TeaP3AlexanderPrime.Turn(boss, bait.Position);
        }, file, line);
        fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played || NextBait(cone, firedAt) is not { } bait || cone.Fire(action, bait.Position) is not { } shot) return;
            firedAt.Add(bait);
            var verdicts = new Verdicts();
            foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive() && shot.Covers(member.Position)).ToList())
            {
                if (!HitBefore(member, at)) leavesOn(member);
                else if (!TeaParty.Invulnerable(member)) verdicts.Kill(member, actionId, ConeOnAVulnerable);
            }
            fight.World.Events.Add(deathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    // The living member closest to the boss that its cones have not yet gone at.
    private SimCharacter? NextBait(TeaBossCone cone, HashSet<SimCharacter> firedAt)
        => cone.ClosestN(PerRole.All.Length).FirstOrDefault(member => !firedAt.Contains(member));

    // Already hit by a cone, or by Severity, whose vulnerabilities still hold.
    private bool HitBefore(SimCharacter member, float at)
        => hitUntil.GetValueOrDefault(member, float.NegativeInfinity) > at
           || fight.Plaints.PhysicallyVulnerableUntil(member) > at
           || fight.Plaints.MagicallyVulnerableUntil(member) > at;

    // Held until the thaw, then its full time.
    private void Lasts(SimCharacter member, ushort status, float seconds, float at)
    {
        var lasts = seconds + Math.Max(0f, ThawsAt - at);
        member.AddStatus(status, lasts);
        hitUntil[member] = Math.Max(hitUntil.GetValueOrDefault(member, float.NegativeInfinity), at + lasts);
    }

    private void Show(SimCharacter member, ushort status)
    {
        member.AddStatus(status);
        shown.Add((member, status));
    }
}
