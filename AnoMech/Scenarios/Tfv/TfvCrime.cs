using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Crime and Punishment: Sin Bearer grows by itself, slowly on a holder of Dark Vengeance and fast on any other, and at sixteen
// goes off round its bearer and passes to somebody it hits, who has to be rid of Doom at once.
internal sealed class TfvCrime
{
    private const int GoesOffAt = 16;
    private const float ReachesTheFirstAfter = 6.77f, ShowsOnTheFirstAfter = 7.39f;
    private const float GrowsInTheDarkEvery = 1.91f, GrowsInTheLightEvery = 0.4f;
    private const float BearerLasts = 60f, WithoutSinLasts = 120f, DoomLasts = 4f, CleansedAfter = 2f;
    private const float AFrame = 0.1f;

    private readonly TfvFight fight;
    private int stacks;
    private float grewAt;

    public TfvCrime(TfvFight fight)
    {
        this.fight = fight;
        fight.Presses.Pressed += Hear;
    }

    public SimCharacter? Bearer { get; private set; }

    // How many times it has passed on.
    public int Passes { get; private set; }

    // When it goes off if its bearer keeps the Vengeance it has.
    public float GoesOff => Bearer is { } bearer ? grewAt + (GoesOffAt - stacks) * Every(bearer) : float.PositiveInfinity;

    public static bool CanBear(SimCharacter member) => member.IsAlive() && !member.HasStatus(StatusId.WithoutSin) && !member.HasStatus(StatusId.SinBearer);

    public void Play(float bar)
    {
        fight.Bar(bar, () => fight.Eater, ActionId.CrimeAndPunishment);
        SimCharacter? first = null;
        fight.Clock.Add(bar + ReachesTheFirstAfter, () =>
        {
            first = fight.OnOrInsteadOf(fight.State.FirstSinBearer);
            if (first is not null) fight.Eater?.CastFromHelper(ActionId.SinBearer, first, at: first.Placement());
        });
        fight.Clock.Add(bar + ShowsOnTheFirstAfter, () =>
        {
            if (first is not null) Takes(first, since: fight.Now - (ShowsOnTheFirstAfter - ReachesTheFirstAfter), doomed: false);
        });
    }

    // Before a run's later start: who has passed it on, each with when it did, and who has borne it since the last of them.
    public void HandedDown(IReadOnlyList<(PartyRole Role, float At)> passed, PartyRole? bearer)
    {
        Passes = passed.Count;
        foreach (var (role, at) in passed)
            if (WithoutSinLasts - (fight.Now - at) is > 0f and var left) fight.World.Party.Living(role)?.AddStatus(StatusId.WithoutSin, left);
        if (bearer is { } lastOf && fight.World.Party.Living(lastOf) is { } last) Takes(last, passed[^1].At, doomed: true);
    }

    private void Takes(SimCharacter member, float since, bool doomed)
    {
        (Bearer, stacks, grewAt) = (member, 1, since);
        member.AddStatus(StatusId.SinBearer, BearerLasts, 1);
        if (!doomed || fight.Now >= since + DoomLasts) return;
        member.AddStatus(StatusId.Doom, since + DoomLasts - fight.Now);
        fight.Clock.Add(since + CleansedAfter, () => CleanseFor(member));
    }

    private void Grows(SimCharacter bearer)
    {
        stacks++;
        bearer.AddStatus(StatusId.SinBearer, bearer.FindStatus(StatusId.SinBearer)?.RemainingTime ?? BearerLasts, 1);
    }

    private static float Every(SimCharacter bearer) => TfvVengeance.ColourOf(bearer) == TfvColour.Dark ? GrowsInTheDarkEvery : GrowsInTheLightEvery;

    public void Tick()
    {
        if (Bearer is not { } bearer) return;
        if (!bearer.IsAlive())
        {
            Bearer = null;
            return;
        }
        var due = grewAt + Every(bearer);
        if (fight.Now < due) return;
        // Turned from Dark to Light, it is long past due and grows at once.
        grewAt = fight.Now - due > AFrame ? fight.Now : due;
        Grows(bearer);
        if (stacks >= GoesOffAt) GoesOffRound(bearer);
    }

    private void GoesOffRound(SimCharacter bearer)
    {
        Bearer = null;
        bearer.RemoveStatus(StatusId.SinBearer);
        bearer.AddStatus(StatusId.WithoutSin, WithoutSinLasts);
        fight.Eater?.CastFromHelper(TfvActions.SinExplosion, at: bearer.Placement(), originator: bearer);
    }

    public void Hear(ActionResolved resolved)
    {
        if (resolved.Action != TfvActions.SinExplosion) return;
        // UNVERIFIED: which of several it goes to.
        if (resolved.Hits.Where(CanBear).OrderBy(hit => Vector2.Distance(hit.Position.Flat(), resolved.Origin.Position.Flat())).FirstOrDefault() is not { } next)
        {
            fight.HitEveryone(TfvActions.SinBigBurst, resolved.Origin.Position.Flat());
            return;
        }
        Passes++;
        Takes(next, fight.Now, doomed: true);
    }

    // Grief's Drain Aether takes the last one's.
    public void DrainedOff()
    {
        Bearer?.RemoveStatus(StatusId.SinBearer);
        Bearer = null;
    }

    // A human in the healer's seat cleanses by itself, unless its job has nothing to do it with.
    private void CleanseFor(SimCharacter doomed)
    {
        if (fight.World.Party.Living(PartyRole.RegenHealer) is not { } healer || !doomed.HasStatus(StatusId.Doom)) return;
        if (fight.World.Party.IsHuman(PartyRole.RegenHealer) && PartyPresets.SkipRoleForJob(Natives.BattleCharas.LocalPlayer.ClassJob).IsHealer()) return;
        (healer as SimNpc)?.PlayAction(ActionId.Esuna);
        doomed.RemoveStatus(StatusId.Doom);
    }

    private void Hear(TfvPress press)
    {
        if (press.ActionId is not (ActionId.Esuna or ActionId.WardensPaean)) return;
        foreach (var (_, member) in fight.Living)
            if (press.WentAt(member)) member.RemoveStatus(StatusId.Doom);
    }

    public static void Hear(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Doom, Reason: StatusLossReason.Expired })
            lost.Holder.Die(SimCharacterDeathExtensions.Environment, "Doom ran out: whoever takes Sin Bearer has to be cleansed within four seconds");
    }
}
