using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// What LPDU's split strat asks of each seat where the fight leaves a choice.
//
// The Chakrams part: as J Kick lands each tank crosses the middle, so that its boss walks onto the centre, and everyone
// takes the clock 4 y out (MT north, M1 north-east, H2 east, R2 south-east, OT south, R1 south-west, H1 west, M2
// north-west). As the chakrams' bars show, each seat goes to its spot at the edge, 50 degrees or more off the chakrams'
// axis, and comes back to the clock once they have gone off. After Photon each damage dealer walks onto the support
// counter-clockwise of it (M1 the main tank, M2 H1, R1 the off tank, R2 H2) until the two carry one colour, and the pair
// goes to its spots: the main tank to the north wall, with whoever has Compressed Lightning at the edge 5 y beside it;
// the water on D, the other healer north of it and each ranged without the lightning south or south-east of it; each
// melee without it on Brute Justice's flank, M1 south-east of him and M2 south-west, or, where he rests just east of the
// main tank's walk north, M1 south-south-east and M2 due east; the off tank 5.5 y due south of Cruise Chaser, stepping
// to his east side as Spin Crusher's bar shows. As the water goes off its members leave it along their own bearings, its
// carrier once the tornado has risen.
//
// After Gavel both tanks take the bosses to the west wall and stack there for Double Rocket Punch; the physical ranged
// crosses to the east wall alone to bait Super Jump and steps along it once Brute Justice has landed; the other five
// walk west out of Apocalyptic Ray's reach as Super Jump's bar shows.
//
// The one piece of strat the scenario reads, for each part's chat lines naming the human's duties, and the chakrams' line
// as they appear. A human tank's include where it takes its boss, since each boss walks after a tank out of its reach and
// no move of the strat's reaches a human, and the cooldown the punch asks of a tank's job.
public sealed class TeaP2BjccPlan
{
    public PartyRole HumanSeat { get; }
    public uint HumanJob { get; }

    public TeaP2BjccPlan(PartyRole humanSeat, uint humanJob)
    {
        HumanSeat = humanSeat;
        HumanJob = humanJob;
    }

    // The human's job as their client has it.
    public static TeaP2BjccPlan For(SimParty party)
        => new(party.PlayerRole, party.Player is null ? 0u : Natives.BattleCharas.LocalPlayer.ClassJob);

    // The human sits in a tank's seat on a tank's job.
    public bool HumanTanks => HumanSeat.IsTank() && PartyPresets.SkipRoleForJob(HumanJob).IsTank();

    public PartyRole BaitsSuperJump => PhysRangedDps;

    public static readonly IReadOnlyList<PartyRole> DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Each damage dealer's partner for the first pass, the support counter-clockwise of it on the clock, and back.
    public static PartyRole PassPartner(PartyRole seat) => seat switch
    {
        MeleeDpsA => MainTank,
        MeleeDpsB => RegenHealer,
        PhysRangedDps => OffTank,
        CasterDps => ShieldHealer,
        MainTank => MeleeDpsA,
        RegenHealer => MeleeDpsB,
        OffTank => PhysRangedDps,
        _ => CasterDps,
    };

    // Each seat's bearing on the clock, 3.9 y out.
    public static float ClockBearing(PartyRole seat) => seat switch
    {
        MainTank => 0f,
        MeleeDpsA => 45f,
        ShieldHealer => 90f,
        CasterDps => 135f,
        OffTank => 180f,
        PhysRangedDps => 225f,
        RegenHealer => 270f,
        _ => 315f,
    };

    // Each seat's bearing at the edge for the chakrams, 17.5 y out: on its own clock bearing, but 50 degrees or more off
    // the chakrams' axis and 12 or more from its neighbour, in clock order, with the melee either side of the main tank.
    // With the chakrams north and south, the main tank 50, M1 62 and M2 74 as the strat gives them.
    public static float WallBearing(PartyRole seat, TeaP2ChakramAxis axis)
    {
        float[] bearings = axis switch
        {
            TeaP2ChakramAxis.NorthSouth => [50f, 62f, 74f, 90f, 130f, 230f, 243f, 270f],
            TeaP2ChakramAxis.NortheastSouthwest => [343f, 355f, 331f, 95f, 135f, 175f, 275f, 287f],
            TeaP2ChakramAxis.EastWest => [0f, 12f, 348f, 140f, 152f, 180f, 220f, 320f],
            _ => [17f, 29f, 5f, 85f, 185f, 197f, 225f, 265f],
        };
        return bearings[Array.IndexOf(WallOrder, seat)];
    }

    private static readonly PartyRole[] WallOrder = [MainTank, MeleeDpsA, MeleeDpsB, ShieldHealer, CasterDps, OffTank, PhysRangedDps, RegenHealer];

    // The chat lines naming the human's duties in each part the run plays.
    public IReadOnlyList<string> ChatLines(Func<TeaP2BjccPart, bool> plays)
    {
        var lines = new List<string>();
        if (plays(TeaP2BjccPart.Chakrams))
        {
            lines.Add(EveryonesChakramsLine());
            lines.Add(ChakramsLine());
        }
        if (plays(TeaP2BjccPart.SuperJump)) lines.Add(SuperJumpsLine());
        return lines;
    }

    // As the chakrams appear: where the human's spot at the edge is for their axis.
    public string WallSpotLine(TeaP2ChakramAxis axis)
    {
        var line = $"Chakrams {AxisName(axis)}: your spot is at the edge, {Where(WallBearing(HumanSeat, axis))}. "
                   + "Each chakram faces the player its line runs through: the lines are laid now, through the clock";
        return HumanSeat == MeleeDpsB && axis == TeaP2ChakramAxis.NorthSouth
            ? line + ". You cross the main tank and M1 both ways: go out through the middle, and come back round the north of them"
            : line;
    }

    private string EveryonesChakramsLine()
        => $"Your clock spot: {Compass(ClockBearing(HumanSeat))}, 4 y from the centre. The Nisi pass on a touch: keep 2 y or more from everyone "
           + "but your partner, and keep clear in front of anyone walking: the game draws a walking player a little behind where it is. "
           + "When the chakrams' bars show in the enemy list, go to your spot at the edge, a step inside it (it is posted as the chakrams appear), "
           + "and wait there until the chakrams have gone off; then come back to your clock spot: the circles left at the edge go off a few seconds later";

    private string ChakramsLine()
    {
        if (HumanSeat == MainTank)
            return "Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you, "
                   + "and after each of his casts he holds still for two seconds. As he lands, walk through the centre to 8 y past it and wait there "
                   + "until he has walked onto the centre (he sets off once he turns targetable, 3 s after he lands); then go to your clock spot north. "
                   + "Take him with you for the chakrams. Once you and M1 carry the same colour, go to the north wall, at the edge past A: "
                   + "whoever has Compressed Lightning stands at the edge 4 to 5 y beside you, and only the two of you may be within 8 y of it as it runs out";
        if (HumanSeat == OffTank)
            return "Your Cruise Chaser: he stays put while you are within 8.5 y of him, and beyond that walks after you until he is 7.5 y from you, "
                   + "and after each of his casts he holds still for three seconds: from Optical Sight on he does not move until Photon has gone off. "
                   + "As he appears, walk through the centre to 8 y past it and wait there until he has walked onto the centre (he sets off 3 s after he appears); "
                   + "then go to your clock spot south. Take him with you for the chakrams, there before Optical Sight's bar. "
                   + "Once you and R1 carry the same colour, stand 5 to 6 y due south of him before Spin Crusher's bar, and go by then even if R1 has not come: "
                   + "it is a wide cone 10 y deep where he faces as the bar starts. Step out to his east side as the bar shows: it pushes a tank it hits a few yalms back";
        if (HumanSeat is RegenHealer or ShieldHealer)
            return $"Stand still for the pass: {Name(PassPartner(HumanSeat))} comes to you. Once you both carry the colour, go: if Compressed Water is on you, "
                   + "onto D; if not, 4 y north of D. The water needs three or more within 8 y of its carrier as it goes off. If it is on you, stay on D "
                   + "as it goes off until the tornado rises under you, a second later, then leave east, toward the middle: the tornado rises where you stand. "
                   + "If not, leave the moment it goes off, straight north, away from D: a tornado rises on D a second later. "
                   + "A few seconds after it rises it starts to drain the nearest player near it: keep well away";
        var ranged = HumanSeat is PhysRangedDps or CasterDps;
        var itsSideOfBruteJustice = HumanSeat == MeleeDpsA
            ? "south-east of him, or, where he rests just east of the main tank's walk north, south-south-east of him"
            : "south-west of him, or, where he rests just east of the main tank's walk north, due east of him, clear of that walk";
        return $"Your first pass: after Photon walk onto {Name(PassPartner(HumanSeat))}, the support counter-clockwise of you, until you both carry the colour; "
               + "then go to your split spot. If Compressed Lightning is on you, take it to the main tank at the north wall: stand at the edge 4 to 5 y "
               + "beside it, on the side away from Brute Justice's melee, alone with it" + (ranged ? "; go up that side outside the melee" : "")
               + ". Otherwise "
               + (ranged
                   ? $"stack in the water, 4 y {(HumanSeat == PhysRangedDps ? "south" : "south-east")} of D, and as it goes off leave straight away from D on that side"
                   : $"stand at the edge of Brute Justice's target circle where he rests: {itsSideOfBruteJustice}; more than 8 y from the lightning");
    }

    private string SuperJumpsLine()
    {
        if (HumanSeat == MainTank)
            return "Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you. "
                   + "After Gavel take him to the west wall; the off tank stacks on you there. "
                   + "Double Rocket Punch is a tank buster on you, shared with whoever stands within 3 y: the off tank and nobody else"
                   + (HumanTanks ? ", and it needs a cooldown up as its bar ends" : "")
                   + ". Stay at the wall after it: Apocalyptic Ray reaches 25.5 y from where he lands";
        if (HumanSeat == OffTank)
            return "Your Double Rocket Punch: stand on the main tank at the west wall, within 3 y of it as the bar ends: it is shared between the two of you"
                   + (HumanTanks ? ", and it needs a cooldown up" : "")
                   + ". Cruise Chaser stays put while you are within 8.5 y of him and walks after you beyond that. Stay at the wall for Apocalyptic Ray";
        if (HumanSeat == BaitsSuperJump)
            return "Your Super Jump: cross to the east wall, alone, and be the player farthest from Brute Justice as its bar ends: "
                   + "he lands on that player and hits everyone else within 10 y of it. Once he has landed, step 6 to 7 y along the wall, to his side: "
                   + "he then fires Apocalyptic Ray back across the arena, a wide cone 25.5 y deep, five times";
        return "Your Super Jump and Apocalyptic Ray: stay more than 3 y from the tanks for Double Rocket Punch, and leave the east wall to the physical ranged: "
               + "Brute Justice lands on whoever is farthest from him. When Super Jump's bar shows, walk west past the D marker: the ray reaches 25.5 y from where he lands";
    }

    private static string Name(PartyRole seat) => seat switch
    {
        MainTank => "the main tank",
        OffTank => "the off tank",
        RegenHealer => "H1",
        ShieldHealer => "H2",
        MeleeDpsA => "M1",
        MeleeDpsB => "M2",
        PhysRangedDps => "R1",
        _ => "R2",
    };

    private static string AxisName(TeaP2ChakramAxis axis) => axis switch
    {
        TeaP2ChakramAxis.NorthSouth => "north and south",
        TeaP2ChakramAxis.NortheastSouthwest => "north-east and south-west",
        TeaP2ChakramAxis.EastWest => "east and west",
        _ => "south-east and north-west",
    };

    private static readonly string[] CompassPoints = ["north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"];

    private static string Compass(float bearing) => CompassPoints[(int)MathF.Round(Wrap(bearing) / 45f) % 8];

    // The waymarks at the edge's side, by their bearings from the centre (EU: A north, B north-east, 2 east, C south, D west).
    private static readonly (float Bearing, string Mark)[] Marks = [(0f, "A"), (56f, "B"), (90f, "2"), (180f, "C"), (270f, "D")];

    // A bearing at the edge in words: its compass point, and where it lies against the nearest waymark.
    private static string Where(float bearing)
    {
        var (markBearing, mark) = Marks.MinBy(each => MathF.Abs(Signed(bearing - each.Bearing)));
        var off = Signed(bearing - markBearing);
        if (MathF.Abs(off) <= 4f) return $"{Compass(bearing)}, past {mark}";
        if (MathF.Abs(off) > 25f) return Compass(bearing);
        var toward = off > 0f ? MathF.Floor(markBearing / 90f + 1f) * 90f : MathF.Ceiling(markBearing / 90f - 1f) * 90f;
        return $"{Compass(bearing)}, a little {Compass(toward)} of {mark}";
    }

    private static float Wrap(float degrees) => (degrees % 360f + 360f) % 360f;

    private static float Signed(float degrees)
    {
        var wrapped = Wrap(degrees);
        return wrapped > 180f ? wrapped - 360f : wrapped;
    }
}
