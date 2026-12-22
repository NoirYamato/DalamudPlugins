using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P4KefkaSays;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

// One run's rolls, and what they ask of each seat.
public sealed class UmadP4KefkaSaysPhaseState
{
    // Where the run starts (Start from), and when that is on the phase's clock.
    public UmadP4KefkaSaysPhasePart StartsWith { get; }
    public float StartsAt => UmadP4KefkaSaysPhaseParts.FightClock(StartsWith);

    public UmadP4KefkaSaysState Rolls { get; }

    // Party setup, which only a strat reads.
    public Automarkers Automarkers { get; }
    public bool PartyCalls { get; }

    internal SimEnemy? Kefka { get; set; }

    public UmadP4KefkaSaysPhaseState(SimWorld world, UmadP4KefkaSaysPhaseStateOverrides overrides)
    {
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UmadP4KefkaSaysPhaseParts.All);
        Rolls = new UmadP4KefkaSaysState(world.Rng, world.Party, overrides.Rolls(world.Party.PlayerRole, world.Rng.Fork("umad-p4-own")));
        Automarkers = overrides.Automarkers;
        PartyCalls = overrides.PartyCalls;
    }

    // Of the five casts: three Mystery Magics, the ones Kefka stores, and their release.
    public IceRoll Ice(int cast) => new(Rolls.Mystery[cast].BlizzardOffset == 0, Orb(Rolls.Mystery[cast].Blizzard == KefkaCast.BlizzardReal));

    public ThunderRoll Thunder(int cast) => new(Rolls.Mystery[cast].LightningOrientation < 0f, Rolls.Mystery[cast].LightningOffset,
        Orb(Rolls.Mystery[cast].Lightning == KefkaCast.LightningReal));

    private static UmadOrb Orb(bool real) => real ? UmadOrb.True : UmadOrb.Fake;

    // The support and the DPS whose element hits on its own, of the ones that run out first (0) or last (1): lightning, or
    // water if the Grand Cross lied.
    public (PartyRole Support, PartyRole Dps) Alone(int set)
    {
        var slot = Rolls.ElemTrue[set] ? 2 : 3;
        return (Rolls.ElemRoles[set][slot], Rolls.ElemRoles[set][slot + 4]);
    }

    public bool IsAlone(PartyRole seat, int set) => Alone(set) is var (support, dps) && (seat == support || seat == dps);

    public (PartyRole Support, PartyRole Dps) Shriekers(int set) => (Shrieks(set)[0], Shrieks(set)[4]);

    public bool ShriekReal(int set) => set == 0 ? Rolls.Wave1True : Rolls.Wave2True;

    private RoleList Shrieks(int set) => set == 0 ? Rolls.Wave1 : Rolls.Wave2;

    // Each seat's Acceleration Bomb: the set it goes off with, and whether it wants them still (real) or moving.
    public (int Set, bool Real) Bomb(PartyRole seat)
    {
        var (first, second) = (Slot(Rolls.Wave1, seat), Slot(Rolls.Wave2, seat));
        return first < 2 ? (first, Rolls.Wave1True) : (second == 0 ? 1 : 0, Rolls.Wave2True);
    }

    private static int Slot(RoleList wave, PartyRole seat) => Array.IndexOf(wave.List, seat) % 4;

    // Whether `seat` takes the light on the left, looking at Neo Exdeath: its own wound's under Beyond Death, the other
    // under Allagan Field, whether or not the Grand Cross or the Flood lied.
    public bool TakesTheLeft(PartyRole seat)
    {
        var place = Array.IndexOf(Rolls.Wave3.List, seat);
        var wantsWhite = Rolls.Wounds[place] == Rolls.ShowsBeyondDeath(place);
        return wantsWhite == (Rolls.Antilights[0].Antilight == Antilight.White);
    }
}
