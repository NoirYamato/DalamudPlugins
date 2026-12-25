using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public sealed partial class AmtSwordmasterPartyFinderAi
{
    private const float ReadsItsWayAhead = 0.8f;
    private const float FastestOnFoot = 8f;
    private const float TakesTheOtherSide = 2.5f;
    private const float AStepOffItsSpot = 2.2f, AStepIsLessThan = 0.6f;
    private const float StandsByHim = 12f;

    private Vector2? wasAt;
    private Vector2 goesTo;
    private bool mirrored;

    private void ForgetTheHuman()
    {
        wasAt = null;
        goesTo = Vector2.Zero;
        mirrored = false;
    }

    private PartyRole? Human => world.Party.Seats.Roles.Where(role => world.Party.IsHuman(role) && world.Party.Living(role) is not null).Select(role => (PartyRole?)role).FirstOrDefault();

    private void WatchTheHuman()
    {
        if (Human is not { } human)
        {
            wasAt = null;
            return;
        }
        var stands = Spot(human);
        var gone = (stands - (wasAt ?? stands)) / LooksEvery;
        if (gone.Length() > FastestOnFoot) gone *= FastestOnFoot / gone.Length();
        wasAt = stands;
        goesTo = stands + gone * ReadsItsWayAhead;
    }

    private bool HasStopped => Human is { } human && Vector2.Distance(goesTo, Spot(human)) < AStepIsLessThan;

    private Vector2? TowardTheHuman => Human is not null && Vector2.Distance(goesTo, Him) is > 1f and < StandsByHim ? Vector2.Normalize(goesTo - Him) : null;

    private Vector2 WithTheHumansLayout(PartyRole role, Func<PartyRole, Vector2> layout, PartyRole prey, PartyRole circle)
    {
        if (Human is not { } human) return layout(role);
        var its = layout(human);
        if (MathF.Abs(its.Y) > TakesTheOtherSide)
        {
            var side = goesTo.Y * MathF.Sign(its.Y);
            if (side > TakesTheOtherSide) mirrored = false;
            else if (side < -TakesTheOtherSide) mirrored = true;
        }
        else mirrored = false;
        var turned = new Vector2(1f, mirrored ? -1f : 1f);
        var off = Spot(human) - its * turned;
        return layout(role) * turned + (off.Length() < AStepOffItsSpot && HasStopped ? off : Vector2.Zero);
    }

    private static T TheOneItTakes<T>(Vector2 goes, params (T Which, Vector2 Lies)[] choices) => choices.MinBy(choice => Vector2.Distance(choice.Lies, goes)).Which;
}
