using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P4KefkaSays;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

// What the first two Grand Crosses give a seat: a bomb from one and an element from the other. The shrieks go with the
// first one's short bomb and the second one's long bomb.
public enum UmadP4OwnCrosses
{
    ShortBombThenLightning,
    ShortBombThenWater,
    LongBombThenLightning,
    LongBombThenWater,
    LightningThenLongBomb,
    LightningThenShortBomb,
    WaterThenLongBomb,
    WaterThenShortBomb,
}

public enum UmadP4OwnFlood { WhiteBeyondDeath, WhiteAllaganField, BlackBeyondDeath, BlackAllaganField }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UmadP4KefkaSaysPhaseStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public UmadP4KefkaSaysPhasePart? StartFrom { get; set; }

    // Real is true, fake false. The names are those the phase's setup has always been kept under.
    public bool? ExdeathCast1Real { get; set; }
    public ExdeathCast2Mode ExdeathCast2 { get; set; }
    public bool? ExdeathCast3Real { get; set; }
    public bool? ExdeathCast4Real { get; set; }
    public bool? ChaosCast1Real { get; set; }
    public bool? ChaosCast2Real { get; set; }
    public bool? InfernoFirst { get; set; }

    // Whether the first Grand Cross's lightning and water run out before the second's.
    public bool? FirstCrossShort { get; set; }
    public UmadP4OwnCrosses? OwnCrosses { get; set; }

    public UmadP4OwnFlood? OwnFlood { get; set; }

    // Where Neo Exdeath comes for the Flood, clockwise from the north.
    public int? FloodSpot { get; set; }
    public bool? WhiteOnTheLeft { get; set; }

    public bool? ThunderReal { get; set; }
    public bool? BlizzardReal { get; set; }
    // Whether Mana Release lets each go as it was stored.
    public bool? ReleaseKeepsThunder { get; set; }
    public bool? ReleaseKeepsBlizzard { get; set; }

    public Automarkers Automarkers { get; set; } = Automarkers.On;
    public bool PartyCalls { get; set; } = true;

    internal UmadP4KefkaSaysStateOverrides Pin { get; set; } = new();

    // The picks on top of the pins, as the mechanics' own state takes them.
    internal UmadP4KefkaSaysStateOverrides Rolls(PartyRole own, Rng rng)
    {
        var rolls = new UmadP4KefkaSaysStateOverrides
        {
            ExdeathCast1Real = ExdeathCast1Real ?? Pin.ExdeathCast1Real,
            ExdeathCast2 = ExdeathCast2 == ExdeathCast2Mode.Auto ? Pin.ExdeathCast2 : ExdeathCast2,
            ExdeathCast3Real = ExdeathCast3Real ?? Pin.ExdeathCast3Real,
            ExdeathCast4Real = ExdeathCast4Real ?? Pin.ExdeathCast4Real,
            ChaosCast1Real = ChaosCast1Real ?? Pin.ChaosCast1Real,
            ChaosCast2Real = ChaosCast2Real ?? Pin.ChaosCast2Real,
            InfernoFirst = InfernoFirst ?? Pin.InfernoFirst,
            Wave1First = FirstCrossShort ?? Pin.Wave1First,
            Wave1 = Pin.Wave1,
            Wave3 = Pin.Wave3,
            Wounds = Pin.Wounds,
            NeoExdeathDirection = FloodSpot is { } spot ? Direction.All[spot] : Pin.NeoExdeathDirection,
            Antilight0White = WhiteOnTheLeft ?? Pin.Antilight0White,
        };
        Pin.BlizzardReal.CopyTo(rolls.BlizzardReal, 0);
        Pin.LightningReal.CopyTo(rolls.LightningReal, 0);
        Pin.BlizzardOffset.CopyTo(rolls.BlizzardOffset, 0);
        Pin.LightningOffset.CopyTo(rolls.LightningOffset, 0);
        Pin.LightningOrientation.CopyTo(rolls.LightningOrientation, 0);
        Pin.Wave2Swaps.CopyTo(rolls.Wave2Swaps, 0);
        Store(rolls.LightningReal, ThunderReal, ReleaseKeepsThunder, rng);
        Store(rolls.BlizzardReal, BlizzardReal, ReleaseKeepsBlizzard, rng);

        if (OwnCrosses is { } crosses)
        {
            var (first, other) = ((int)crosses / 2, (int)crosses % 2 == 1);
            rolls.Wave1 = Seated(rolls.Wave1, own, Group(own) + first, rng);
            rolls.Wave2Swaps[Group(own) / 2 + (first < 2 ? 1 : 0)] = other != (first % 2 == 1);
        }
        if (OwnFlood is { } flood)
        {
            var slot = Group(own) + (int)flood % 2 + 2 * rng.NextInt(2);
            rolls.Wave3 = Seated(rolls.Wave3, own, slot, rng);
            rolls.Wounds = [.. rolls.Wounds ?? Enumerable.Range(0, 8).Select(_ => rng.NextBool())];
            rolls.Wounds[slot] = flood is UmadP4OwnFlood.WhiteBeyondDeath or UmadP4OwnFlood.WhiteAllaganField;
        }
        return rolls;
    }

    // The fourth of the five casts is the one stored, and the fifth its release.
    private static void Store(bool?[] real, bool? stored, bool? keeps, Rng rng)
    {
        real[3] = stored ?? real[3];
        if (keeps is not { } kept) return;
        real[3] ??= rng.NextBool();
        real[4] = real[3] == kept;
    }

    private static int Group(PartyRole seat) => seat.IsDps() ? 4 : 0;

    // Supports in the first four places and DPS in the others, `own` in the one asked for.
    private static PartyRole[] Seated(PartyRole[]? order, PartyRole own, int place, Rng rng)
    {
        List<PartyRole> seats = [.. order ?? [.. rng.Shuffle(PerRole.All.Where(seat => !seat.IsDps())), .. rng.Shuffle(PerRole.All.Where(seat => seat.IsDps()))]];
        var from = seats.IndexOf(own);
        (seats[from], seats[place]) = (seats[place], seats[from]);
        return [.. seats];
    }
}
