using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

// P2's Enumerations: two damage dealers marked as Missile Command's markers show, and as they resolve a circle round each
// marked one still alive, where it stands then, of everyone within P2Geometry.EnumerationRadius of it, the marked one
// among them. Anyone in both kills everyone in either; else a circle that holds other than P2Rules.EnumerationHolds kills
// everyone in it, a tank under its invulnerability too, as upstream's Wormhole plays the same row. UNVERIFIED: that fewer
// than three die (of the circles seen holding one or two by the client's positions, only one, a pair, was hit), that an
// invulnerability takes nobody through it (nobody under one was seen in a circle), and that one in both kills everyone in
// either, which the fight was never seen to.
public sealed class TeaP2Enumerations(SimWorld world, HelperCast castFromHelper)
{
    internal const string AnEnumerationHeldTheWrongCount =
        "An Enumeration did not hold exactly three: each goes off round its marked player and must hold three players, the marked one among them";
    internal const string InBothEnumerations =
        "Stood in both Enumerations: a player in both sets off both, and everyone in either dies";

    private readonly List<SimCharacter> marked = [];

    // Whom the markers went on, living as they showed, in seat order.
    public IReadOnlyList<SimCharacter> Marked => marked;

    public void Mark(IReadOnlyList<PartyRole> seats)
    {
        marked.Clear();
        foreach (var seat in seats)
            if (world.Party.Get(seat) is { } member && member.IsAlive())
            {
                member.AttachLockonVfx(P2LockonId.Enumeration);
                marked.Add(member);
            }
    }

    public void Resolve()
    {
        var circles = marked.Where(member => member.IsAlive()).Select(member =>
        {
            castFromHelper(Actions.Enumeration, member.Position, new Placement(member.Position, 0f));
            return world.Party.ActiveMembers().Where(other => TeaParty.Apart(other.Position, member.Position) <= P2Geometry.EnumerationRadius).ToList();
        }).ToList();
        var verdicts = new Verdicts();
        var inBoth = circles.Count == 2 && circles[0].Intersect(circles[1]).Any();
        foreach (var circle in circles)
            foreach (var member in circle)
                if (inBoth) verdicts.Kill(member, P2ActionId.Enumeration, InBothEnumerations);
                else if (circle.Count != P2Rules.EnumerationHolds) verdicts.Kill(member, P2ActionId.Enumeration, AnEnumerationHeldTheWrongCount);
        verdicts.Deal();
    }
}
