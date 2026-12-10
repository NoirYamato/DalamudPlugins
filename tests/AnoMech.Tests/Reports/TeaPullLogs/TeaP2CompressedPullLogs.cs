using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// Compressed Water and Lightning from Link-up on: whom they land on and for how long, the stacks they go off as, whom
// they move to, the Resistance Downs, and a carrier's death.
internal sealed class TeaP2CompressedPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 the water and the lightning";

    // How far the sheet's 8 y may read off, with the client's positions of players who mostly stand still.
    private const double Reach = 8, ReachTolerance = 0.6;

    private readonly List<string> firstOn = [], stacks = [], successors = [], lone = [], punishings = [], shortWaveDetails = [];
    private int firstWater, firstWaterOnAHealer, firstLightning, firstLightningOnADamageDealer;
    private readonly List<double> seconds = [], resistanceSeconds = [], hitFrom = [], missedFrom = [], punishedAfter = [];
    private int resistanceDowns, resistanceOnTheOldCarrier;
    private int shortWaves, shortWavesAllDied, fullWaves, fullWavesLived, thunders, thundersOfTwo, crowdedThunders, crowdedAllDied;
    private int loneThunders, loneTookItBack, waterMoves, waterToAnother, lightningMoves, lightningToTheOther, carriersDied, carrierDeathsPunished;
    private int punishingEvents, punishingWipes, punishingPairs, punishingPairsWiped;
    private readonly LethalHits underResistance = new();

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObserveTheLanding(fight);
        foreach (var gain in fight.Gains(TeaP2LogIds.Compressed).Concat(fight.Gains(TeaP2LogIds.ResistanceDowns)))
            (TeaP2LogIds.Compressed.Contains(gain.Status) ? seconds : resistanceSeconds).Add(gain.Duration);
        foreach (var volley in fight.Volleys(P2ActionId.CrashingWave)) ObserveTheStack(fight, volley, water: true);
        foreach (var volley in fight.Volleys(P2ActionId.CrashingThunder)) ObserveTheStack(fight, volley, water: false);
        ObserveTheDeadCarriers(fight);
    }

    private void ObserveTheLanding(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var first = fight.Gains(TeaP2LogIds.Compressed).ToList();
        if (first.Count == 0) return;
        var landing = first.Where(g => PullLog.Seconds(first[0].Time, g.Time) < 0.2).ToList();
        foreach (var gain in landing)
        {
            var water = gain.Status == P2StatusId.CompressedWater;
            var living = pull.Living(gain.Time).ToList();
            if (water && living.Any(fight.IsHealer))
            {
                firstWater++;
                if (fight.IsHealer(gain.Target)) firstWaterOnAHealer++;
            }
            if (!water && living.Any(fight.IsDamageDealer))
            {
                firstLightning++;
                if (fight.IsDamageDealer(gain.Target)) firstLightningOnADamageDealer++;
            }
            firstOn.Add($"{fight.Name}: {pull.StatusName(gain.Status)} on {pull.Who(gain.Target)}");
        }
    }

    // One element going off: who carried it, who it hit and who it missed, what became of them, and whom it moved to.
    private void ObserveTheStack(TeaP2Fight fight, List<ActHit> volley, bool water)
    {
        var pull = fight.Pull;
        var at = volley[0].Time;
        var status = water ? P2StatusId.CompressedWater : P2StatusId.CompressedLightning;
        var resistance = water ? P2StatusId.WaterResistanceDown : P2StatusId.LightningResistanceDown;
        var carrier = pull.Statuses.Where(s => !s.Gained && s.Status == status && PullLog.Seconds(s.Time, at) is >= 0 and < 0.3).Select(s => (uint?)s.Target).LastOrDefault();
        var centre = pull.Where(volley[0].Source, at) ?? (carrier is { } c ? pull.Positions.At(c, at)?.Position : null);
        if (carrier is not { } holder || centre is not { } middle) return;
        var hit = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
        // Only those standing still: the client draws a walker late, by a yalm or more at a run.
        foreach (var player in pull.Living(at))
            if (fight.StillAround(player, at, 0.3, 0.2f) is { } spot)
                (hit.Any(h => h.Target == player) ? hitFrom : missedFrom).Add(Vector2.Distance(spot, middle));
        var counted = hit.Where(h => pull.Outcome(h) is HitOutcome.Killed or HitOutcome.Survived).ToList();
        var resisted = hit.Where(h => HeldAt(pull, resistance, h.Target, at)).ToList();
        underResistance.Observe(pull, resisted, h => $"{pull.ActionName(h.Action)} at K {Spread.F(fight.K(h.Time))} under its Resistance Down");
        // The sim plays no health: only a whole player's death says what the stack's rule does.
        var fresh = counted.Where(h => !resisted.Contains(h) && fight.Whole(h.Target, at)).ToList();
        var died = fresh.Count(h => pull.Outcome(h) == HitOutcome.Killed);
        if (water && fresh.Count > 0)
        {
            if (hit.Count < P2Rules.CrashingWaveNeeds)
            {
                shortWaves++;
                if (died == fresh.Count) shortWavesAllDied++;
                shortWaveDetails.Add($"{fight.Name} at K {Spread.F(fight.K(at))}: {hit.Count} in it, {string.Join(", ", hit.Select(h => pull.Who(h.Target)))}; "
                                     + $"{died} of the {fresh.Count} whole died of it");
            }
            else
            {
                fullWaves++;
                if (died == 0) fullWavesLived++;
            }
        }
        if (!water && fresh.Count > 0)
        {
            thunders++;
            if (hit.Count == P2Rules.CrashingThunderTakes && died == 0) thundersOfTwo++;
            if (hit.Count > P2Rules.CrashingThunderTakes)
            {
                crowdedThunders++;
                if (died == fresh.Count) crowdedAllDied++;
            }
        }
        stacks.Add($"{fight.Name} at K {Spread.F(fight.K(at))}: {pull.ActionName(volley[0].Action)} on {pull.Who(holder)}, {hit.Count} in it "
                   + $"({string.Join(", ", hit.Select(h => $"{pull.Who(h.Target)} {pull.Describe(h)}"))})");

        var next = fight.Gains(status).Where(g => PullLog.Seconds(at, g.Time) is > 0.2 and < 1.5).Cast<ActStatus?>().FirstOrDefault();
        var down = fight.Gains(resistance).Where(g => PullLog.Seconds(at, g.Time) is > 0.2 and < 1.5).ToList();
        resistanceDowns += down.Count;
        resistanceOnTheOldCarrier += down.Count(d => d.Target == holder);
        if (next is not { } moved) return;
        if (water)
        {
            waterMoves++;
            var others = hit.Where(h => h.Target != holder).Select(h => h.Target).ToList();
            if (others.Contains(moved.Target)) waterToAnother++;
            var rank = others.OrderBy(p => pull.Distance(p, holder, at) ?? double.MaxValue).ToList().IndexOf(moved.Target);
            successors.Add($"{fight.Name} at K {Spread.F(fight.K(at))}: the water to {pull.Who(moved.Target)}"
                           + (rank >= 0 ? $", the {Ordinal(rank + 1)} nearest of the {others.Count} it hit besides its carrier" : ", not one it hit"));
        }
        else if (hit.Count == 1 && hit[0].Target == holder)
        {
            loneThunders++;
            var tookBack = moved.Target == holder && down.Any(d => d.Target == holder);
            if (tookBack) loneTookItBack++;
            lone.Add($"{fight.Name} at K {Spread.F(fight.K(at))}: {pull.Who(holder)} alone in the thunder, {(tookBack ? "took it back with its Resistance Down" : $"the lightning to {pull.Who(moved.Target)}")}");
        }
        else
        {
            lightningMoves++;
            var others = hit.Where(h => h.Target != holder).Select(h => h.Target).ToList();
            if (others.Count == 1 && others[0] == moved.Target) lightningToTheOther++;
            successors.Add($"{fight.Name} at K {Spread.F(fight.K(at))}: the lightning to {pull.Who(moved.Target)}"
                           + (others.Contains(moved.Target) ? $", one of the {others.Count} it hit besides its carrier" : ", not one it hit"));
        }
    }

    private static bool HeldAt(TeaPull pull, uint status, uint player, DateTimeOffset at)
        => pull.Holdings(status).Any(h => h.Holder == player && h.From < at && at < h.To);

    // A carrier that died with its element: the Punishing that follows its death, and whether the party fell to it.
    private void ObserveTheDeadCarriers(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var punishing = fight.Volleys(P2ActionId.PunishingWave).Concat(fight.Volleys(P2ActionId.PunishingThunder)).OrderBy(v => v[0].Time).ToList();
        foreach (var death in pull.Deaths.Where(d => d.Died >= fight.JKick && fight.InP2(d.Died)))
        {
            var carried = TeaP2LogIds.Compressed.Where(status => HeldAt(pull, status, death.Player, death.Died.AddSeconds(-0.01))).ToList();
            if (carried.Count == 0) continue;
            carriersDied++;
            if (punishing.FirstOrDefault(v => PullLog.Seconds(death.Died, v[0].Time) is > -0.05 and < 0.5) is not { } after) continue;
            carrierDeathsPunished++;
            punishedAfter.Add(PullLog.Seconds(death.Died, after[0].Time));
        }
        foreach (var volley in punishing)
        {
            var living = pull.Living(volley[0].Time.AddSeconds(-0.05)).ToList();
            if (living.Count == 0) continue;
            punishingEvents++;
            var standing = pull.Living(volley[0].Time.AddSeconds(3)).Count();
            if (standing == 0) punishingWipes++;
            // The other element's Punishing within a second and a half, either side: the chain.
            if (punishing.Any(v => v[0].Action != volley[0].Action && Math.Abs(PullLog.Seconds(v[0].Time, volley[0].Time)) < 1.5))
            {
                punishingPairs++;
                if (standing == 0) punishingPairsWiped++;
            }
            var hits = volley.Where(h => h.HitSomeone).ToList();
            punishings.Add($"{fight.Name} at K {Spread.F(fight.K(volley[0].Time))}: {pull.ActionName(volley[0].Action)} on {hits.Count} of {living.Count} living, "
                           + $"killing {hits.Count(h => pull.Outcome(h) == HitOutcome.Killed)}; {standing} alive 3 s on");
        }
    }

    private static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "Compressed Water lands on a healer",
            SimSource.Line(TeaP2Source.State, "IReadOnlyList<PartyRole> water = rolls.NextBool()"), "on either healer, each as likely",
            firstWater == 0 ? "no Link-up with a healer alive" : $"{firstWaterOnAHealer} of {firstWater} on a healer",
            firstWater == 0 ? Verdict.NotInTheseLogs : firstWaterOnAHealer == firstWater ? Verdict.Matches : Verdict.Differs)
        {
            Details = firstOn,
        };

        yield return new LogFinding(Section, "Compressed Lightning lands on a damage dealer",
            SimSource.Line(TeaP2Source.State, "var lightning = rolls.Shuffle(DamageDealers);"),
            "on any damage dealer, each as likely; with none alive, the main tank, then the off tank",
            firstLightning == 0 ? "no Link-up with a damage dealer alive" : $"{firstLightningOnADamageDealer} of {firstLightning} on a damage dealer",
            firstLightning == 0 ? Verdict.NotInTheseLogs : firstLightningOnADamageDealer == firstLightning ? Verdict.Matches : Verdict.Differs);

        var lasts = new Spread(seconds);
        yield return new LogFinding(Section, "The compressed debuffs' seconds, as they land and each time they move",
            TeaP2Source.Constant("float FirstCompressed ="), $"{P2Duration.FirstCompressed} s as they land, {P2Duration.CompressedAfterItMoves} s each time they move",
            lasts.Describe(" s"), lasts.Count == 0 ? Verdict.NotInTheseLogs
            : Math.Abs(lasts.Min - P2Duration.FirstCompressed) <= 0.05 && Math.Abs(lasts.Max - P2Duration.CompressedAfterItMoves) <= 0.05 ? Verdict.Matches
            : Verdict.Differs);

        var resisted = new Spread(resistanceSeconds);
        yield return new LogFinding(Section, "Each Resistance Down: on the element's old carrier, and its seconds",
            TeaP2Source.Constant("float ResistanceDown ="), $"{P2Duration.ResistanceDown} s, on whoever carried the element as it went off",
            resisted.Count == 0 ? "no Resistance Down"
                : $"{resisted.Describe(" s")}; {resistanceOnTheOldCarrier} of the {resistanceDowns} landing after a go-off on its old carrier",
            resisted.Count == 0 ? Verdict.NotInTheseLogs
            : Math.Abs(resisted.Min - P2Duration.ResistanceDown) <= 0.05 && Math.Abs(resisted.Max - P2Duration.ResistanceDown) <= 0.05
              && resistanceOnTheOldCarrier == resistanceDowns ? Verdict.Matches
            : Verdict.Differs);

        var (inIt, outOfIt) = (new Spread(hitFrom), new Spread(missedFrom));
        yield return new LogFinding(Section, "A stack takes in everyone within the sheet's 8 y of its carrier: how far from its centre those it hit and missed stood",
            SimSource.Line(TeaP2Source.Compressed, "Everyone living within the sheet's reach of the carrier"), $"{Reach} y, the sheet's, centre to centre",
            inIt.Count + outOfIt.Count == 0 ? "no stack went off"
                : $"hit up to {Spread.F(inIt.Max)} y (n={inIt.Count}); missed from {Spread.F(outOfIt.Min)} y (n={outOfIt.Count}). Client positions",
            inIt.Count == 0 || outOfIt.Count == 0 ? inIt.Count + outOfIt.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : inIt.Max <= Reach + ReachTolerance && outOfIt.Min >= Reach - ReachTolerance ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = stacks,
        };

        yield return new LogFinding(Section, "Crashing Wave shared by fewer than three kills everyone in it",
            SimSource.Line(TeaP2Source.Compressed, "internal const string WaterSharedByTooFew ="), $"fewer than {P2Rules.CrashingWaveNeeds} in it: all of them die",
            shortWaves == 0 ? "no wave was shared by fewer than three" : $"{shortWavesAllDied} of {shortWaves} such waves killed all in them",
            shortWaves == 0 ? Verdict.NotInTheseLogs : shortWavesAllDied == shortWaves ? Verdict.Matches : Verdict.Differs)
        {
            Details = shortWaveDetails,
        };

        yield return new LogFinding(Section, "Crashing Wave shared by three or more kills nobody without its Resistance Down",
            TeaP2Source.Constant("int CrashingWaveNeeds ="), $"{P2Rules.CrashingWaveNeeds} or more in it: nobody dies of it",
            fullWaves == 0 ? "no wave of three or more" : $"{fullWavesLived} of {fullWaves} such waves killed nobody",
            fullWaves == 0 ? Verdict.NotInTheseLogs : fullWavesLived == fullWaves ? Verdict.Matches : Verdict.Differs);

        yield return new LogFinding(Section, "Crashing Thunder takes exactly two: more kill everyone in it",
            TeaP2Source.Constant("int CrashingThunderTakes ="), $"{P2Rules.CrashingThunderTakes} in it, its carrier among them, live; more all die",
            thunders == 0 ? "no thunder hit anyone"
                : $"{thundersOfTwo} of {thunders} thunders took two and killed nobody; {crowdedThunders} took more ({crowdedAllDied} of them killed all in them)",
            thunders == 0 ? Verdict.NotInTheseLogs
            : crowdedAllDied < crowdedThunders ? Verdict.Differs
            : crowdedThunders > 0 ? Verdict.Matches
            : Verdict.Inconclusive);

        yield return new LogFinding(Section, "A lightning carrier alone in its stack takes the lightning back, under its own Resistance Down",
            SimSource.Line(TeaP2Source.Compressed, "or back to its carrier alone in it"), "it takes it back for a fresh 29 s, and dies at the next go-off",
            loneThunders == 0 ? "no carrier stood alone in its thunder" : $"{loneTookItBack} of {loneThunders} took it back with its Resistance Down",
            loneThunders == 0 ? Verdict.NotInTheseLogs : loneTookItBack == loneThunders ? Verdict.Matches : Verdict.Differs)
        {
            Details = lone,
        };

        yield return new LogFinding(Section, "Whom the water moves to: a player it hit, other than its carrier",
            SimSource.Line(TeaP2Source.State, "var waterMovesTo = rolls.Shuffle(PerRole.All);"), "the first seat of a rolled order that it hit, its carrier left out",
            waterMoves == 0 ? "the water never moved" : $"{waterToAnother} of {waterMoves} times to one it hit besides its carrier; which of them is below",
            waterMoves == 0 ? Verdict.NotInTheseLogs : waterToAnother == waterMoves ? Verdict.Matches : Verdict.Differs)
        {
            Details = successors,
        };

        yield return new LogFinding(Section, "Whom the lightning moves to: the other one it hit",
            SimSource.Line(TeaP2Source.Compressed, "MinBy(member => TeaParty.Apart(member.Position, carrier.Position))"),
            "another living player it hit, the nearest its carrier first",
            lightningMoves == 0 ? "the lightning never moved on" : $"{lightningToTheOther} of {lightningMoves} times to the one other it hit",
            lightningMoves == 0 ? Verdict.NotInTheseLogs : lightningToTheOther == lightningMoves ? Verdict.Matches : Verdict.Differs);

        yield return underResistance.Finding(Section, "A stack on a player under that element's Resistance Down kills it",
            SimSource.Line(TeaP2Source.Compressed, "internal const string SecondCrashingWave ="), "it dies, a tank's invulnerability aside");

        var after = new Spread(punishedAfter);
        yield return new LogFinding(Section, "A carrier's death sets off its element's Punishing",
            TeaP2Source.Constant("float PunishingAfterItsCarrierDies ="), $"{P2Duration.PunishingAfterItsCarrierDies} s after its death",
            carriersDied == 0 ? "no carrier died with its element"
                : $"{carrierDeathsPunished} of {carriersDied} carriers' deaths set one off, {after.Describe(" s", "0.000")} after the first 0-HP line",
            carriersDied == 0 ? Verdict.NotInTheseLogs
            : carrierDeathsPunished == carriersDied && LogFinding.Compare(after, P2Duration.PunishingAfterItsCarrierDies, 0.05) == Verdict.Matches ? Verdict.Matches
            : Verdict.Differs);

        yield return new LogFinding(Section, "A Punishing wipes the party",
            SimSource.Line(TeaP2Source.Compressed, "UNVERIFIED for a party at full health"),
            "everyone dies: no health is played, and the wipe stands in for the chain in which the other carrier's Punishing follows",
            punishingEvents == 0 ? "no Punishing with anyone alive"
                : $"{punishingWipes} of {punishingEvents} left nobody alive 3 s on; of the {punishingPairs} that came with the other element's, {punishingPairsWiped} did, and of the "
                  + $"{punishingEvents - punishingPairs} alone, {punishingWipes - punishingPairsWiped}",
            punishingEvents == 0 ? Verdict.NotInTheseLogs : punishingWipes == punishingEvents ? Verdict.Matches : Verdict.Differs)
        {
            Details = punishings,
        };
    }
}
