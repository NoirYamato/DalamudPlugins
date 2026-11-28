using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

// One unseen mine Hidden Minefield left: where it lies, when on the run's clock it was laid, and when it went off.
public sealed record TeaP2Mine(Vector3 At, float LaidAt)
{
    public float? WentOffAt { get; internal set; }
}

// The unseen mines Hidden Minefield leaves where its circles land, from their landing until each goes off. Nothing is
// drawn for them, and the bots do not walk round them: the off tank sets them off. The first living player in seat order
// whose centre comes within P2Geometry.MineStep of one sets it off, once, and it goes off round its own centre as Hidden
// Mine: whoever set it off dies on a non-tank seat, or, a human tank on a tank's job, short of
// P2Rules.HiddenMineMitigation counting no invulnerability; everyone else within the sheet's 8 y of the mine dies. No
// invulnerability takes anyone through a mine. One nobody has set off by SetOffWhatIsLeft goes off as Shrapnel and kills
// everyone. UNVERIFIED: that the blast kills those near it outright, and that a non-tank dies; the fight was only seen to
// hit whoever set a mine off, and to leave none.
public sealed class TeaP2Mines(SimWorld world, TeaPresses presses, HelperCast castFromHelper)
{
    internal const string NonTankOnAMine =
        "Set off a hidden mine as a non-tank: one goes off under whoever walks onto where its circle lay, a hit only a tank's cooldowns take";
    internal const string MineWithoutMitigation =
        "Set off a hidden mine without enough mitigation: each needs a tank's cooldown up, and an invulnerability does not take you through it";
    internal const string InAMinesBlast =
        "Stood near a hidden mine as it went off: it hits everyone within 8 y of it, not only whoever set it off";
    internal const string AMineWasLeft =
        "A hidden mine was left: one nobody has walked onto goes off as Hidden Mine Shrapnel and kills everyone";

    private readonly List<TeaP2Mine> laid = [];

    // Every mine laid this run, in order, gone off or not.
    public IReadOnlyList<TeaP2Mine> Laid => laid;

    public bool AnyLive => laid.Any(mine => mine.WentOffAt is null);

    public void Lay(Vector3 at) => laid.Add(new TeaP2Mine(new Vector3(at.X, 0f, at.Z), world.Events.Elapsed));

    // Every mine still live goes off as Shrapnel, and everyone dies, once.
    public void SetOffWhatIsLeft()
    {
        var left = laid.Where(mine => mine.WentOffAt is null).ToList();
        if (left.Count == 0) return;
        foreach (var mine in left)
        {
            mine.WentOffAt = world.Events.Elapsed;
            castFromHelper(Actions.HiddenMineShrapnel, at: new Placement(mine.At, 0f));
        }
        world.Party.WipeAllPlayers(P2ActionId.Shrapnel, AMineWasLeft);
    }

    internal void Tick()
    {
        foreach (var mine in laid.Where(mine => mine.WentOffAt is null).ToList())
            if (world.Party.ActiveMembers().FirstOrDefault(member => TeaParty.Apart(member.Position, mine.At) <= P2Geometry.MineStep) is { } stepper)
                GoesOff(mine, stepper);
    }

    // A press heard just before counts.
    private void GoesOff(TeaP2Mine mine, SimCharacter stepper)
    {
        presses.CatchUp();
        mine.WentOffAt = world.Events.Elapsed;
        castFromHelper(Actions.HiddenMine, mine.At, new Placement(mine.At, 0f));
        var verdicts = new Verdicts();
        if (!TeaParty.OnATankSeat(stepper)) verdicts.Kill(stepper, P2ActionId.HiddenMine, NonTankOnAMine);
        else if (TeaParty.ShortOfMitigation(stepper, P2Rules.HiddenMineMitigation, P2ActionId.HiddenMine, world.Party))
            verdicts.Kill(stepper, P2ActionId.HiddenMine, MineWithoutMitigation);
        var reach = Natives.Data.Action(P2ActionId.HiddenMine)?.EffectRange ?? 0f;
        foreach (var member in world.Party.ActiveMembers().Where(member => !ReferenceEquals(member, stepper) && TeaParty.Apart(member.Position, mine.At) <= reach).ToList())
            verdicts.Kill(member, P2ActionId.HiddenMine, InAMinesBlast);
        verdicts.Deal();
    }
}
