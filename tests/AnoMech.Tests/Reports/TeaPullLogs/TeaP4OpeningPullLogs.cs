using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// What stands as P4 begins, at P 0: the music, the arena's slots, where he stands and faces, Enigma Codex, and his clones.
internal sealed class TeaP4OpeningPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 as it begins";

    // What a P4 run sets: the zone's slots at every run's start, then the phase's own over them.
    internal static IReadOnlyDictionary<uint, uint> SimSlots
    {
        get
        {
            var slots = TeaConstants.ArenaStates.Select((state, i) => (Slot: (uint)(i + 1), Flags: ((uint)state << 16) | state))
                                    .ToDictionary(s => s.Slot, s => s.Flags);
            foreach (var (state, slot) in P4MapEffect.AfterTheThaw) slots[slot] = state;
            return slots;
        }
    }

    private readonly List<string> music = [], slotDetails = [], spots = [], codex = [], clones = [];
    private int musicMatches, musicSeen, slotPulls, slotDiffers, spotsSeen, spotsOff, codexSeen, codexShort, clonesSeen;

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        var zero = fight.Zero;

        if (pull.MusicAtReset.Concat(pull.Music).Where(m => m.Time <= zero).Cast<ActMusic?>().LastOrDefault() is { } bgm)
        {
            musicSeen++;
            if (bgm.Bgm == P4BgmOf) musicMatches++;
            music.Add($"{fight.Name}: BGM {bgm.Bgm} from P {Spread.F(fight.P(bgm.Time))}");
        }

        var shown = pull.MapEffectsAtReset.Concat(pull.MapEffects).Where(m => m.Time <= zero).GroupBy(m => m.Slot)
                        .Select(g => g.OrderBy(m => m.Time).Last()).OrderBy(m => m.Slot).ToList();
        if (shown.Count > 0)
        {
            slotPulls++;
            var off = shown.Where(m => SimSlots.GetValueOrDefault(m.Slot) != m.Flags).ToList();
            if (off.Count > 0) slotDiffers++;
            slotDetails.Add($"{fight.Name}: " + string.Join(", ", shown.Select(m => $"slot {m.Slot} {m.Flags:X8} (P {Spread.F(fight.P(m.Time), "0.0")})"
                                                                                + (SimSlots.TryGetValue(m.Slot, out var sim) && sim != m.Flags ? $", the sim {sim:X8}" : "")))
                            + (SimSlots.Keys.Except(shown.Select(m => m.Slot)) is var unseen && unseen.Any() ? $"; no line for slot {string.Join(", ", unseen)}" : ""));
        }

        if (pull.Where(fight.Alexander, zero) is { } at)
        {
            var heading = pull.Moves.Where(m => m.Actor == fight.Alexander && m.Time <= zero.AddSeconds(15)).Select(m => (m.Time, (double)m.Heading))
                              .Concat(pull.CastsAt.Where(c => c.Source == fight.Alexander && c.Time <= zero.AddSeconds(15)).Select(c => (c.Time, (double)c.Heading)))
                              .OrderBy(s => s.Time).Select(s => (double?)s.Item2).LastOrDefault();
            spotsSeen++;
            var local = TeaPull.Local(at);
            var facing = heading is { } h ? TeaP4Fight.Facing(h) : (double?)null;
            if (local.Length() > SpotWithin || facing is { } f && TeaP4Fight.Apart(f, SimFacing) > FacingWithin) spotsOff++;
            spots.Add($"{fight.Name}: {TeaPull.Spot(at)}" + (facing is { } bearing ? $", facing {Spread.F(bearing, "0.0")} by P 15" : ", no facing logged by P 15"));
        }

        var living = pull.Living(zero).ToList();
        if (living.Count > 0)
        {
            codexSeen++;
            var holders = pull.Holdings(TeaConstants.StatusId.EnigmaCodex).Where(h => h.From <= zero && zero < h.To).Select(h => h.Holder).ToHashSet();
            var held = living.Count(holders.Contains);
            if (held < living.Count) codexShort++;
            codex.Add($"{fight.Name}: {held} of the {living.Count} living hold it at P 0");
        }

        foreach (var clone in fight.Clones)
        {
            var added = pull.Objects.Where(o => o.Added && o.Actor == clone).Select(o => o.Time)
                            .Concat(pull.Combatants.Where(c => c.Added && c.Actor == clone).Select(c => c.Time)).Order().Cast<DateTimeOffset?>().FirstOrDefault();
            if (added is not { } when || fight.P(when) is < -5 or > 10) continue;
            clonesSeen++;
            var hidden = pull.ModelStatuses.Where(m => m.Actor == clone && m.Time <= when.AddSeconds(0.5)).Select(m => (uint?)m.Status).LastOrDefault();
            clones.Add($"{fight.Name}: one added at P {Spread.F(fight.P(when))} on {TeaPull.Spot(pull.Positions.At(clone, when)?.Position ?? TeaPull.Centre)}"
                       + (hidden is { } status ? $", model status {status}" : ""));
        }
    }

    private const ushort P4BgmOf = Bgm;
    private const float SpotWithin = 0.5f;
    private const double FacingWithin = 10;
    private static double SimFacing => TeaP4Fight.Facing(P4Geometry.AlexanderInTheMiddle.Rotation);

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "The music playing at P 0", TeaP4Source.Constant("public const ushort Bgm ="),
            $"BGM {Bgm} from the run's start",
            musicSeen == 0 ? "no music line by P 0" : $"BGM {P4BgmOf} in {musicMatches} of {musicSeen} pulls",
            musicSeen == 0 ? Verdict.NotInTheseLogs : musicMatches == musicSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = music,
        };

        yield return new LogFinding(Section, "The arena's slots at P 0", TeaP4Source.Constant("[] AfterTheThaw ="),
            "the zone's slots at every run's start, then the phase's over them: "
            + string.Join(", ", SimSlots.OrderBy(s => s.Key).Select(s => $"slot {s.Key} {s.Value:X8}")),
            slotPulls == 0 ? "no slot line by P 0" : $"{slotPulls - slotDiffers} of {slotPulls} pulls show every slot as the sim sets it; each slot's last line by P 0 below",
            slotPulls == 0 ? Verdict.NotInTheseLogs : slotDiffers == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = slotDetails,
        };

        yield return new LogFinding(Section, "His spot and facing as he turns targetable", TeaP4Source.Constant("Placement AlexanderInTheMiddle ="),
            $"the middle, facing {Spread.F(SimFacing, "0")}",
            spotsSeen == 0 ? "he is not placed by P 0" : $"{spotsSeen - spotsOff} of {spotsSeen} within {SpotWithin} y of the middle and {FacingWithin} degrees of the facing; the server's spot, his last facing by P 15",
            spotsSeen == 0 ? Verdict.NotInTheseLogs : spotsOff == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = spots,
        };

        yield return new LogFinding(Section, "Enigma Codex on every living seat", SimSource.Line(TeaP4Source.Mechanics, "What P3 would have left on every living seat"),
            "on every living seat from the run's start, with no timer",
            codexSeen == 0 ? "no pull reached P 0" : $"every living player holds it at P 0 in {codexSeen - codexShort} of {codexSeen} pulls",
            codexSeen == 0 ? Verdict.NotInTheseLogs : codexShort == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = codex,
        };

        yield return new LogFinding(Section, "His clones from the phase's start", SimSource.Line(TeaP4Source.Projections, "public void Spawn(float at, IReadOnlyList<float> bearings"),
            "spawned hidden 2 s before a Fate Calibration shows them",
            clonesSeen == 0 ? "no clone added by P 10" : $"{clonesSeen} clones added from P -5 to 10",
            LogFinding.Unplayed(clonesSeen))
        {
            Details = clones,
        };
    }
}
