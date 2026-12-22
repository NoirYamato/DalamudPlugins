using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

// Which of an Orchestra's two sets of Holy a healer or DPS takes: the one that falls on three of them at random, or the
// one on the three closest to Kefka.
public enum UmadP5OwnHoly { First, Second }

// The four corners, clockwise from the north-east, as Forsaken Ground opens them.
public enum UmadP5Corner { NorthEast, SouthEast, SouthWest, NorthWest }

// The player's picks for the phase. Null, or Random, leaves a roll to the run.
public sealed class UmadP5UltimaKefkaStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public UmadP5UltimaKefkaPart? StartFrom { get; set; }

    // The side of Kefka that Flood's first two waves miss, clockwise from the north, and which way it then turns.
    public int? FloodSafeSide { get; set; }
    public bool? FloodTurnsClockwise { get; set; }

    public UmadP5OwnHoly? OwnFirstOrchestra { get; set; }
    public UmadP5OwnHoly? OwnSecondOrchestra { get; set; }

    public CelestriadDebuff? OwnDebuff { get; set; }
    public CelestriadElementOrder? DoubleOrder { get; set; }
    public CelestriadElementOrder? SectorOrder { get; set; }
    public bool FixedLitTowers { get; set; }
    public CatastrophicVariantOverride FirstChoice { get; set; }
    public CatastrophicVariantOverride SecondChoice { get; set; }

    public ExaFlareOrder LeftOrder { get; set; }
    public ExaFlareOrder RightOrder { get; set; }

    // The corner that opens with the middle, always one of the two in the south, and the one left for the third circles.
    public bool? FirstCornerIsSouthEast { get; set; }
    public UmadP5Corner? ThirdCorner { get; set; }
    // Of the two edges on either side of the party, whether the third circles take the one clockwise of it.
    public bool? ThirdEdgeIsClockwise { get; set; }

    // For tests: whom every hit that picks a seat at random picks, when it can; and Celestriad's whole roll.
    internal PartyRole? Struck { get; set; }
    internal UmadP5CelestriadStateOverrides CelestriadPin { get; set; } = new();

    internal UmadP5FloodStateOverrides Flood(Rng rng)
    {
        if (FloodSafeSide is null && FloodTurnsClockwise is null) return new();
        // Each safe side is one pair of marches, and which of the two leads turns it one way or the other.
        var (neSwReversed, nwSeReversed) = (FloodSafeSide ?? rng.NextInt(4)) switch
        {
            0 => (true, true),
            1 => (true, false),
            2 => (false, false),
            _ => (false, true),
        };
        return new()
        {
            LineNeSw = neSwReversed ? FloodDirection.Reversed : FloodDirection.Forward,
            LineNwSe = nwSeReversed ? FloodDirection.Reversed : FloodDirection.Forward,
            NeSwFirst = (FloodTurnsClockwise ?? rng.NextBool()) != (neSwReversed == nwSeReversed),
        };
    }

    internal UmadP5CelestriadStateOverrides Celestriad(PartyRole own) => new()
    {
        DoubleOrder = DoubleOrder ?? CelestriadPin.DoubleOrder, SectorOrder = SectorOrder ?? CelestriadPin.SectorOrder,
        FixedLitTowers = FixedLitTowers || CelestriadPin.FixedLitTowers,
        Set1 = FirstChoice == CatastrophicVariantOverride.Random ? CelestriadPin.Set1 : FirstChoice,
        Set3 = SecondChoice == CatastrophicVariantOverride.Random ? CelestriadPin.Set3 : SecondChoice,
        // Under its seat as well, which is what counts while a session is hosted.
        Debuff = OwnDebuff is { } debuff ? new PerRoleSetting<CelestriadDebuff> { Mine = debuff, [own] = debuff } : CelestriadPin.Debuff,
    };

    internal UmadP5ExaflaresStateOverrides Exaflares() => new() { LeftOrder = LeftOrder, RightOrder = RightOrder };
}
