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
// Missile Command: the off tank and R1 bait the missiles at the south wall, step north out of them and bait the
// minefield there; the healers, R2 and the melee wait on their spots by the two Enumeration stacks until the markers,
// when H1, M2 and M1 take the stack west of the middle and H2, R2 and R1 the one north-east of it, M1 and R1 trading
// stacks when both markers fall on one stack's damage dealers. The ice tank takes the ice beside the tornado, north of
// it for the main tank and south for the off tank. Once Enumeration has gone off the off tank sets off both mines, its
// own first, and each damage dealer passes again with its support, R1 once both mines have gone off; each pair parts at
// once for the second water and lightning.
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

    public static IReadOnlyList<PartyRole> DamageDealers => TeaP2BjccState.DamageDealers;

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

    // The chat lines naming the human's duties in each part the run plays, in the fight's order.
    public IReadOnlyList<string> ChatLines(Func<TeaP2BjccPart, bool> plays)
        => Enum.GetValues<TeaP2BjccPart>().Where(plays).SelectMany(part => PartsLines(part, plays)).ToList();

    // The lines that come as `part` begins, in a run that plays the parts `runPlays` names.
    public IReadOnlyList<string> PartsLines(TeaP2BjccPart part, Func<TeaP2BjccPart, bool> runPlays) => part switch
    {
        TeaP2BjccPart.Chakrams => [EveryonesChakramsLine(), ChakramsLine(runPlays(TeaP2BjccPart.MissileCommand))],
        TeaP2BjccPart.MissileCommand => [MissileCommandLine(), EveryonesMissileCommandLine],
        TeaP2BjccPart.Verdict => [.. VerdictLines()],
        TeaP2BjccPart.SuperJump => [SuperJumpsLine()],
        _ => [],
    };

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

    private string ChakramsLine(bool missileCommandFollows)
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
               + (HumanSeat == PhysRangedDps && missileCommandFollows
                   ? ", and once it has gone off leave the north wall at once for the south wall, east of C: you bait Missile Command there"
                   : "")
               + ". Otherwise "
               + (ranged
                   ? $"stack in the water, 4 y {(HumanSeat == PhysRangedDps ? "south" : "south-east")} of D, and as it goes off leave straight away from D on that side"
                   : $"stand at the edge of Brute Justice's target circle where he rests: {itsSideOfBruteJustice}; more than 8 y from the lightning");
    }

    private string MissileCommandLine()
    {
        if (HumanSeat == MainTank)
            return "Missile Command: hold Brute Justice at the north wall. If the ice marker comes on you, take it to the tornado on D and stand on its north side, "
                   + "a little east of due north (north-north-east of its centre, not toward A: that far round, the Ice Missile reaches the left stack), "
                   + "8 to 10 y from its centre: nearer, the tornado draws you with its tether and its Drainage kills you and whoever stands near you; farther, "
                   + "the ice does not freeze it as it lands, and much farther it does not as it grows either, and the tornado floods the arena. "
                   + "As the ice lands, walk straight back to the north wall: the puddle grows to about 10 y. Once you stand still there, M1 comes to you "
                   + "for the second pass, and the healer that had the first water stands 4 y beside you for the second lightning (east of you; west if you "
                   + "stand more than about 3 y east of A)";
        if (HumanSeat == OffTank)
            return "Missile Command: as its bar shows, take Cruise Chaser to the south wall, west of C: you and R1 must be the two farthest from Brute Justice. "
                   + "When the first circle shows under you, step 6.5 y north; when the second shows, walk 6.5 y west, out of it. If the ice marker comes on "
                   + "you, go instead to the tornado on D and stand 8 to 10 y south of its centre; then, as the ice lands, walk straight toward where your own "
                   + "second circle stood: your mine goes off on your way out of the ice. Once the ice has landed, walk east toward both unseen mines, each "
                   + "lying where a second circle stood, yours first: each goes off, showing its blast, as you walk onto where its circle was (if none shows, "
                   + "walk on toward the middle of that circle), and hits everyone within 8 y of it"
                   + (HumanTanks ? "; each needs a cooldown up, and an invulnerability does not take you through it" : "")
                   + ". Be through both within about 4 s of the ice landing, then wait about 5 y east of where R1's mine was: R1 comes to you there for the "
                   + "second pass, and only once both have gone off. A mine nobody has set off about 7 s after the ice wipes the party";
        if (HumanSeat == PhysRangedDps)
            return "Missile Command: as its bar shows, stand at the south wall, east of C and of the off tank. When the first circle shows under you, "
                   + "step 6.5 y north; when the second shows, go to your Enumeration spot (posted with the markers). "
                   + "Then wait east of the middle, about 10 y from where both mines lie (where you and the off tank stood as the second circles showed), "
                   + "until the off tank has set off both (each shows a blast): until then keep well away from where the second circles stood, since a mine "
                   + "goes off under whoever walks onto it; then walk onto the off tank. Once your colour is on both of you, take your place in the second "
                   + "water: halfway from B to waymark 2 (on B with Compressed Water)";
        if (HumanSeat is RegenHealer or ShieldHealer)
        {
            var (side, partner) = HumanSeat == RegenHealer ? ("west", "M2") : ("north-east", "R2");
            return $"Missile Command: wait {side} of the middle, by your Enumeration spot (posted with the markers); from north of the tornado, go round it, "
                   + "not near it: from about two seconds into Missile Command it tethers whoever is nearest and close, and its Drainage kills that player "
                   + $"and those beside it. {partner} comes to you there once Enumeration has gone off. Then, if the first water was yours, stand 4 y beside the "
                   + "main tank at the north wall for the second lightning, on its east side (on its west side if it stands more than about 3 y east of A: you carry "
                   + "the water's Resistance Down and the second water goes off on B); if not, take your place in the second water: 4 y from B toward "
                   + "waymark 1 (on B with Compressed Water). Keep out of the ice: it grows to about 10 y";
        }
        if (HumanSeat == MeleeDpsA)
            return "Missile Command: wait 6 y north-east of the middle until the markers show, then take your Enumeration spot, posted with them. "
                   + "Once Enumeration has gone off, walk onto the "
                   + "main tank at the north wall; if the main tank is away with the ice, wait about 5 y south-east of A until it stands still at the wall, "
                   + "then go to it wherever it stands. Step away from it at once: once your old copy runs out a touch hands you a new one too early. "
                   + "Then stand south of Brute Justice, out of both the water and the lightning and more than 10 y from where the ice landed";
        var (healer, wait, end) = HumanSeat == MeleeDpsB
            ? ("H1", "wait 6.5 y north-west of the middle, just north-west of the left stack's centre, until the markers show",
                "stand just north-west of the middle, more than 10 y from where the ice landed and 9 y from either mine until both have gone off")
            : ("H2", "wait north-east of the middle, about 5 y south-west of H2, until the markers show",
                "take your place in the second water: on B with Compressed Water; else, if the healer has it, 4 y from B toward waymark 1, if R1 has it, "
                + "halfway from B to waymark 2, and if anyone else has it, 3.5 y south of where H2 stood for Enumeration");
        return $"Missile Command: {wait}, then take your Enumeration spot, posted with them, 3 to 4 y from {healer}, not touching it until Enumeration has gone "
               + $"off: a touch now is a pass that runs out before the third. Once Enumeration has gone off, walk onto {healer}, then step away from "
               + $"it at once: once your old copy runs out a touch hands you a new one too early. Then {end}";
    }

    private const string EveryonesMissileCommandLine =
        "Keep out of the sludge (it slows you) and the ice, and away from where the second circles stood until the off tank has set both mines off; "
        + "keep 2 y from everyone but your partner, as in the first pass; with Compressed Water on you, take it to B";

    // The Enumeration stacks: left, H1's, about 5 y north-west of the middle, and right, H2's, about 4 y north of waymark
    // 1. H1, M2 and M1 take the left one and H2, R2 and R1 the right, but for M1 and R1, who trade stacks when both
    // markers fall on one stack's damage dealers. The tanks take neither.
    public enum Stack { Left, Right }

    public static Stack? TrioOf(PartyRole seat, IReadOnlyList<PartyRole> marked)
    {
        var trade = marked.All(each => each is MeleeDpsA or MeleeDpsB) || marked.All(each => each is PhysRangedDps or CasterDps);
        return seat switch
        {
            RegenHealer or MeleeDpsB => Stack.Left,
            ShieldHealer or CasterDps => Stack.Right,
            MeleeDpsA => trade ? Stack.Right : Stack.Left,
            PhysRangedDps => trade ? Stack.Left : Stack.Right,
            _ => null,
        };
    }

    // As the markers show: where the human's seat stands for the Enumerations `marked` brings.
    public string EnumerationLine(IReadOnlyList<PartyRole> marked)
    {
        var line = $"Enumeration on {string.Join(" and ", marked.Select(Name))}: ";
        if (TrioOf(HumanSeat, marked) is not { } stack) line += "stay out of both";
        else if (marked.Contains(HumanSeat)) line += $"you are marked: stand on {StacksCentre(stack)}";
        else line += $"join the {(stack == Stack.Left ? "left" : "right")} stack, on its {SideInTheStack(HumanSeat, stack)} side: {StacksCentre(stack)}";
        var trade = marked.All(each => each is MeleeDpsA or MeleeDpsB) ? "melee" : marked.All(each => each is PhysRangedDps or CasterDps) ? "ranged" : null;
        return trade is null ? line : $"{line}. Both are on {trade}: M1 and R1 trade stacks";
    }

    private static string StacksCentre(Stack stack) => stack == Stack.Left
        ? "the left stack's centre, about 5 y north-west of the middle, where H1 (on its south-west side) and M1 (on its east side) wait round it"
        : "the right stack's centre, about 4 y north of waymark 1, where H2 (north-east of it) and R2 (east-south-east of it) wait";

    // An unmarked seat's side of its stack's centre: the healer on its outer side, the flexer, M1 or R1, on its inner
    // side, and the healer's partner, M2 or R2, beside the healer, which it is only while the flexer is marked.
    private static string SideInTheStack(PartyRole seat, Stack stack)
    {
        var left = stack == Stack.Left;
        if (seat is RegenHealer or ShieldHealer) return left ? "south-west" : "north-east";
        return seat is MeleeDpsA or PhysRangedDps ? left ? "east" : "south-west" : left ? "south-east" : "east";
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

    // -- The Verdict part --
    // After the second stacks the main tank, H2, H1 and the off tank take a line north to south through the middle, the
    // off tank in front of Cruise Chaser on its south end, and once the shield is down each damage dealer walks onto a
    // support by its Final Judgment, straight in at the support's place: melee from the west, ranged from the east. Then
    // the third stacks, and for Gavel the line-up east of the ice block, blue nearest it, then purple, orange and green:
    // whoever carries a colour on its place, the other of its colour stepping onto it from the north or the south.

    private IEnumerable<string> VerdictLines()
    {
        yield return "Verdict: as it lands your Final Judgment shows a colour. Gavel, at the end, needs every living player to carry the Final Decree Nisi "
                     + "of that colour as its cast ends, or everyone dies. Keep 2 y from everyone but whom you pass with; a touch hands a Nisi to whoever "
                     + "lacks it, and a second colour kills";
        yield return VerdictLine();
        yield return "Gavel's line-up, after the third stacks, carriers first: come to your colour's place along your side of the line, 4 y off it, and "
                     + "step straight onto it; the others wait well clear (from the third water, 7 y north of their carrier's place) and join their carrier "
                     + "from the north or the south. Then stand still until Gavel's debuffs are gone: a touch still hands a Nisi on";
    }

    private string VerdictLine()
    {
        if (HumanSeat == MainTank)
            return "Your Flarethrower: stay at the north wall until the second lightning has gone off and the tornado has risen on B. Flarethrower goes "
                   + "at whoever is closest to Brute Justice as its bar ends, and burns the tornado if its cone takes it: stand inside his hitbox, "
                   + "about 3 y from his centre on the tornado's side, and never within 8 y of the tornado: from a few seconds after it rises it "
                   + "drains whoever is nearest and close to it. If Brute Justice stands east of A, first walk to halfway between A and D and wait "
                   + "until he has walked to you and stopped (he sets off about two seconds after Verdict's bar ends), then come back to him. "
                   + "After the cone, the north end of the third-pass line, 5.5 y north of the middle. Keep out of the third lightning: you carry "
                   + "its Resistance Down. After the third lightning has gone off, walk to just south-east of your colour's place in the line-up, "
                   + "2 y from it, so that Brute Justice follows you beside the line-up; then take your place if you carry your colour, or join "
                   + "your carrier from the south";
        if (HumanSeat == OffTank)
            return "Your Cruise Chaser: now, as this part begins (or, if the large ice puddle is yours, once it has faded), drag him to the "
                   + "south-west until he stands about 11 y south-west of the middle; set off within about four seconds, or sprint. Then stand "
                   + "6 y north-east of him: as Limit Cut's bar begins he must face the middle (anywhere between due north and due east of him), "
                   + "so that three or more of the party stand in front of his shield. Stay in front of him on the line's south end for the third "
                   + "pass. Take the third lightning with the healer in the south-west, 4 y south of it and never on it: you may each carry a "
                   + "different colour. Then run the west wall clockwise to north of D: he follows and stops on the ice block's west edge. Leave "
                   + "him only as Propeller Wind's bar shows, for the line-up: if you carry your colour, your partner waits on its own place for "
                   + "you, so walk onto yours from the north; if not, join your carrier from the north";
        if (HumanSeat is RegenHealer or ShieldHealer)
            return "Your stacks. If you took the first water: take the second lightning beside the main tank at the north wall, then your "
                   + $"place in the line, {(HumanSeat == ShieldHealer ? "north" : "south")} of the middle, and stand still for the third pass; "
                   + "then take the third lightning to the off tank in the south-west, 4 y north of it and never on it (you may each carry a "
                   + "different colour), and keep out of the third water. If you did not: stack in the second water on B (if it is on you, stay "
                   + "on B until the tornado rises under you, a second after it goes off; if not, leave B as it goes off), then take your place "
                   + "in the line and stand still for the third pass; then " + TheThirdWater("south");
        var ranged = HumanSeat is PhysRangedDps or CasterDps;
        var theirWay = ranged ? "east" : "west";
        var before = ranged
            ? "Second water on B: if it is on you, stay on B until the tornado rises under you, a second after it goes off, then go to your wait; "
              + $"if not, leave B as it goes off. Then wait south-east of the middle, {(HumanSeat == PhysRangedDps ? "toward marker 4" : "nearer the middle")}, "
              + "out of the cone's way. "
            : "Second water: if it is on you (you took it from the first), stay on B until the tornado rises under you, a second after it "
              + "goes off; if not, stay out of the second water and lightning. As Flarethrower's bar begins, stand west of Brute Justice, "
              + $"{(HumanSeat == MeleeDpsA ? 5 : 8)} y from his centre and farther from him than the main tank by a yalm or more. ";
        return before + $"In the third pass, once the shield is down, walk onto your support from the {theirWay}, straight in at its place in the line, "
               + "not along it. Then " + TheThirdWater(HumanSeat switch { MeleeDpsA => "north-west", MeleeDpsB => "west", _ => "south" });
    }

    private static string TheThirdWater(string where)
        => "the third water: if it is on you, stand just west of B and stay until the tornado rises under you, then leave for your place "
           + "in the line-up; if the second water was yours, stay out of it, alone on marker 4; otherwise stand " + where + " of its carrier, 4 to 6 y "
           + "from it and apart from the others (you may each carry a different colour), and leave the water at once as it goes off: a tornado "
           + "rises on its carrier's spot and drains whoever is nearest and close to it";

    // As the Final Judgments land: the colour the human was judged, whom it passes with in the third pass, read off the
    // live table, and its part in the Gavel line-up. It names a holder only where the table has one.
    public string JudgmentLine(TeaP2BjccState state, Func<PartyRole, TeaP2NisiColour?> holds, TeaP2BjccThirdStacks stacks)
    {
        var colour = JudgedOf(state.Verdict, HumanSeat);
        var held = holds(HumanSeat);
        string pass;
        if (DamageDealers.Contains(HumanSeat))
        {
            var from = HumanSeat is PhysRangedDps or CasterDps ? "east" : "west";
            pass = held is { } giving
                ? $"give your {Label(giving)} to {Name(JudgedTheSupport(state.Verdict, giving))}, judged {Label(giving)}: walk onto it from the {from}, "
                  + "straight in at its place in the line"
                : $"walk onto {Holder(HolderOf(Supports, colour, holds), colour, "the support")} from the {from}, straight in at its place in the line";
        }
        else
        {
            pass = held is { } given
                ? $"stand still: {Name(JudgedTheDamageDealer(state.Verdict, given))}, judged {Label(given)}, comes to you"
                : $"stand still: {Holder(HolderOf(DamageDealers, colour, holds), colour, "the damage dealer")} comes to you";
        }
        var lineUp = LineUpRole(HumanSeat, state, stacks);
        var place = lineUp.JoinsCarrier is not { } carrier
            ? $"stand on {Label(colour)}'s place: come to it along your side of the line, 4 y off it, then step straight onto it; the Nisi is yours to carry"
            : $"{Name(carrier)} carries {Label(colour)}: once it stands on or near its place, step onto it from the {(lineUp.FromTheNorth ? "north" : "south")}, "
              + "never along the line";
        return $"Your Final Judgment: {Label(colour)}. Third pass, once the shield is down: {pass}. Gavel's line-up, east of the ice block, blue nearest "
               + $"it, then purple, orange and green, 3 y apart: {place}";
    }

    // Whom `seat` passes with in the third pass, read off the live table and the judgments, among the seats `lives` names
    // (every seat, by default): a damage dealer walks onto a support as WhomItWalksOnto has it, and a support is walked onto
    // by the damage dealer that walks onto it. None with nobody to pass with.
    public static PartyRole? ThirdPassPartner(PartyRole seat, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments,
        Func<PartyRole, TeaP2NisiColour?> holds, Func<PartyRole, bool>? lives = null)
    {
        lives ??= _ => true;
        if (!lives(seat)) return null;
        return DamageDealers.Contains(seat)
            ? WhomItWalksOnto(seat, judgments, holds, lives)
            : DamageDealers.Where(dealer => lives(dealer) && WhomItWalksOnto(dealer, judgments, holds, lives) == seat).Select(dealer => (PartyRole?)dealer).FirstOrDefault();
    }

    // The support `dealer` walks onto in the third pass, of those `mayTake` lets it take: holding no colour, the one that
    // holds its own Final Judgment's colour; holding a colour, the one judged that colour while it holds none.
    public static PartyRole? WhomItWalksOnto(PartyRole dealer, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments,
        Func<PartyRole, TeaP2NisiColour?> holds, Func<PartyRole, bool> mayTake)
    {
        if (holds(dealer) is { } held)
            return Supports.Where(support => mayTake(support) && JudgedOf(judgments, support) == held && holds(support) is null)
                           .Select(support => (PartyRole?)support).FirstOrDefault();
        var own = JudgedOf(judgments, dealer);
        return Supports.Where(support => mayTake(support) && holds(support) == own).Select(support => (PartyRole?)support).FirstOrDefault();
    }

    // In the Gavel line-up the group the first Nisi did not land on carries its colours, as the third pass leaves them, and
    // each of the other group joins the carrier of its own colour, from the side of the line it waits on after the third
    // stacks: from the south the main tank (which brings Brute Justice beside the line-up from the south-east), the
    // lightning's healer and the second water's carrier (marker 4); from the north everyone else, the off tank coming from
    // behind the ice block.
    public static TeaP2BjccLineUp LineUpRole(PartyRole seat, TeaP2BjccState state, TeaP2BjccThirdStacks stacks)
    {
        var colour = JudgedOf(state.Verdict, seat);
        var carriers = state.NisiStartOn == TeaP2NisiStartsOn.Supports ? DamageDealers : Supports;
        if (carriers.Contains(seat)) return new TeaP2BjccLineUp(colour, null, FromTheNorth: false);
        var carrier = carriers.Where(other => JudgedOf(state.Verdict, other) == colour).Select(other => (PartyRole?)other).FirstOrDefault();
        var fromTheSouth = seat == MainTank || seat == stacks.Lightning || seat == stacks.SecondWater;
        return new TeaP2BjccLineUp(colour, carrier, FromTheNorth: !fromTheSouth);
    }

    private static IReadOnlyList<PartyRole> Supports => TeaP2BjccState.Supports;

    private static PartyRole? HolderOf(IReadOnlyList<PartyRole> seats, TeaP2NisiColour colour, Func<PartyRole, TeaP2NisiColour?> holds)
        => seats.Where(seat => holds(seat) == colour).Select(seat => (PartyRole?)seat).FirstOrDefault();

    private static TeaP2NisiColour JudgedOf(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments, PartyRole seat)
        => judgments.First(judged => judged.Seat == seat).Colour;

    private static PartyRole JudgedTheSupport(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments, TeaP2NisiColour colour)
        => judgments.First(judged => Supports.Contains(judged.Seat) && judged.Colour == colour).Seat;

    private static PartyRole JudgedTheDamageDealer(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments, TeaP2NisiColour colour)
        => judgments.First(judged => DamageDealers.Contains(judged.Seat) && judged.Colour == colour).Seat;

    // "H1, which holds blue", or with nobody holding it "the support that holds blue".
    private static string Holder(PartyRole? holder, TeaP2NisiColour colour, string kind)
        => holder is { } seat ? $"{Name(seat)}, which holds {Label(colour)}," : $"{kind} that holds {Label(colour)}";

    private static string Label(TeaP2NisiColour colour) => TeaP2BjccStateOverrides.Label(colour);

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

// Who carries what into the third stacks, once the second water and lightning have moved on: the lightning's next
// carrier, the second water's last carrier, under its Resistance Down, and the third water's carrier.
public sealed record TeaP2BjccThirdStacks(PartyRole? Lightning, PartyRole? SecondWater, PartyRole? ThirdWater);

// A seat's part in the Gavel line-up: its colour, the carrier it joins (none for a carrier), and the side of the line it
// joins from.
public sealed record TeaP2BjccLineUp(TeaP2NisiColour Colour, PartyRole? JoinsCarrier, bool FromTheNorth);
