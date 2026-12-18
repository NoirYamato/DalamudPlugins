using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePlan;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public partial class TeaP3AlexanderPrimeLpduAi
{
    private const float AnInceptionSpotsJitter = 0.15f;
    private const float AnOrbHolderLooksEvery = 0.25f;
    private static readonly int[] TheOrbsOnTheCardinals = [0, 3];

    private readonly HashSet<PartyRole> anOrbHolderSteppedOut = [];

    private void InceptionIntoTheSecondHeat(float start)
    {
        ai.Move(start + 13.9f, EachWaitsBesideHimOrOnItsCrystalSpot, AnInceptionSpotsJitter);
        ai.Move(start + 20.5f, TheOrbHoldersTakeTheirRedDotsOnceTheOrbsAreOnTheirWay, AnInceptionSpotsJitter);
        ai.Move(start + 26.4f, TheCrystalHoldersRunTowardHimOnceTheyDropped, AnInceptionSpotsJitter, sprint: true);
        EveryLook(AnOrbHolderLooksEvery, start + 27.5f, start + 31.5f,
            at => ai.Move(at, TheCardinalOrbHoldersStepTowardHimOnceTheirOrbsWentOff, AnInceptionSpotsJitter));
        ai.Move(start + 32.1f, TheTanksTakeTheFirstTwoFlames, AnInceptionSpotsJitter, sprint: true);
        ai.Move(start + 33.2f, TheSixStackBeyondTheTanksForTheThirdFlame, AnInceptionSpotsJitter, sprint: true);
        ai.Move(start + 42.0f, EveryoneClumpsInTheMiddleForInception, AnInceptionSpotsJitter);
        ai.Move(start + 50.3f, EachSideStacksAQuarterTurnFromWhereTheHeartFlies, AnInceptionSpotsJitter);
        ai.Move(start + 57.6f, EachTakesItsSwordOrJumpSpot, AnInceptionSpotsJitter, sprint: true);
        ai.Move(start + 67.2f, EveryoneOnTheSecondUptimeLayout);
        world.Events.Add(OnThePartsClock(start, SecondProvokeAt, Inception), TheOffTankProvokesHimForTheSecondHeat);
        world.Events.Add(OnThePartsClock(start, SecondSpearsInvulnerabilityAt, Inception), TheOffTankTakesTheSecondSpearsUnderItsInvulnerability);
    }

    private Vector2 OnHisSide(Vector2 withHimNorth) => state.HeStandsNorthForInception ? withHimNorth : withHimNorth with { Y = -withHimNorth.Y };

    private IAiMove EachWaitsBesideHimOrOnItsCrystalSpot()
        => Spots(PerRole.All.Select(seat => (seat, OnHisSide(BesideHimOrOnItsCrystalSpot(seat)))).ToArray());

    private Vector2 BesideHimOrOnItsCrystalSpot(PartyRole seat)
    {
        var orb = state.OrbHolders.ToList().IndexOf(seat);
        return orb >= 0 ? OrbHolderBesideHim(orb) : CrystalSpot(CrystalSlot(seat, state.CrystalHolders));
    }

    private IAiMove TheOrbHoldersTakeTheirRedDotsOnceTheOrbsAreOnTheirWay()
        => Spots(state.OrbHolders.Select((seat, orb) => (seat, OnHisSide(OrbHolderSpot(orb)))).ToArray());

    private IAiMove TheCrystalHoldersRunTowardHimOnceTheyDropped()
        => Spots(state.CrystalHolders.Select(seat => (seat, OnHisSide(CrystalHolderRunsTo(CrystalSlot(seat, state.CrystalHolders))))).ToArray());

    private IAiMove TheCardinalOrbHoldersStepTowardHimOnceTheirOrbsWentOff()
    {
        var steppingOut = TheOrbsOnTheCardinals
            .Where(orb => orb < state.OrbHolders.Count)
            .Select(orb => (Orb: orb, Seat: state.OrbHolders[orb]))
            .Where(holder => !anOrbHolderSteppedOut.Contains(holder.Seat) && ItsOrbWentOffOnIt(holder.Seat))
            .ToList();
        foreach (var holder in steppingOut) anOrbHolderSteppedOut.Add(holder.Seat);
        return Spots(steppingOut.Select(holder => (holder.Seat, OnHisSide(OrbHolderOnceItsOrbIsSpent(holder.Orb)))).ToArray());
    }

    private bool ItsOrbWentOffOnIt(PartyRole seat)
        => world.Party.Get(seat) is { } member && member.IsAlive() && fight.Plasmaspheres.Blasts.Any(blast => ReferenceEquals(blast.SetOffBy, member));

    private IAiMove TheTanksTakeTheFirstTwoFlames()
        => Spots((TakesTheFirstFlame, OnHisSide(FirstFlameSpot)), (TakesTheSecondFlame, OnHisSide(SecondFlameSpot)));

    private IAiMove TheSixStackBeyondTheTanksForTheThirdFlame()
        => Spots(PerRole.All.Where(seat => !seat.IsTank()).Select(seat => (seat, OnHisSide(ThirdFlameSpot(seat)))).ToArray());

    private static IAiMove EveryoneClumpsInTheMiddleForInception()
        => Spots(PerRole.All.Select(seat => (seat, InceptionClumpSpot(seat))).ToArray());

    private IAiMove EachSideStacksAQuarterTurnFromWhereTheHeartFlies()
    {
        if (fight.TrueHeart.FliesTo is not { } to) return Nobody();
        var bearing = float.RadiansToDegrees(MathF.Atan2(to.X, -to.Z));
        return Spots(PerRole.All.Select(seat => (seat, SacramentSide(seat, StacksWithTheSharedSentence(seat), bearing))).ToArray());
    }

    private bool StacksWithTheSharedSentence(PartyRole seat) => seat.IsTank() || seat == state.SharedSentence;

    private IAiMove EachTakesItsSwordOrJumpSpot()
        => Spots(PerRole.All.Select(seat => (seat, SwordSpot(seat, seat == state.RestrainingOrderDps))).ToArray());

    private static IAiMove EveryoneOnTheSecondUptimeLayout()
        => Spots(PerRole.All.Select(seat => (seat, SecondUptimeSpot(seat))).ToArray());

    private void TheOffTankProvokesHimForTheSecondHeat()
    {
        var provoker = TakesTheSecondHeat;
        if (!NobodyPressesFor(provoker) || world.Party.Get(provoker) is not { } member || !member.IsAlive() || fight.Alexander.Enemy is not { } alexander) return;
        fight.Presses.Provoke(member, alexander);
    }

    private void TheOffTankTakesTheSecondSpearsUnderItsInvulnerability()
    {
        var tank = TakesTheSecondHeat;
        if (!NobodyPressesFor(tank) || world.Party.Get(tank) is not { } member || !member.IsAlive()) return;
        fight.Presses.Invulnerability(member);
    }
}
