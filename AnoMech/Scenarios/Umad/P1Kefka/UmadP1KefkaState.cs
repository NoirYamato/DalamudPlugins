using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;

namespace AnoMech.Scenarios.Umad.P1Kefka;

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it. A roll that takes
// one role against the other (Pulse Wave's tethers, each Vitrophyre) is even; Wave Cannon always takes two of each role,
// and Double-Trouble Trap and a fire stack one of each.
public sealed class UmadP1KefkaState
{
    public static readonly IReadOnlyList<PartyRole> Supports =
        [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    public static readonly IReadOnlyList<PartyRole> Dps =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public UmadP1Roles PulseWave { get; }

    // The three Blizzards: with fire, with thunder, and the lone one over the first Gravitas.
    public IReadOnlyList<IceRoll> Ice { get; }
    public UmadP1Fire FirstFire { get; }
    public UmadOrb FirstFireOrb { get; }
    // What the markers show, which a fake orb turns around.
    public UmadP1Fire FirstFireShown => FirstFireOrb == UmadOrb.True ? FirstFire
        : FirstFire == UmadP1Fire.Stack ? UmadP1Fire.Spread : UmadP1Fire.Stack;
    public PartyRole FirstFireSupport { get; }
    public PartyRole FirstFireDps { get; }
    public ThunderRoll SecondThunder { get; }

    public IReadOnlyList<PartyRole> WaveCannon { get; }

    public PartyRole TrapSupport { get; }
    public PartyRole TrapDps { get; }
    // For each of the first two stacks, the seats in the order it passes the Trap to whoever it hit.
    public IReadOnlyList<IReadOnlyList<PartyRole>> TrapPasses { get; }

    // Who the side statue's Vitrophyres take each time; the middle one's Gravitas takes the others.
    public IReadOnlyList<UmadP1Roles> Meteors { get; }
    public IReadOnlyList<UmadP1Half> Cleaves { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from the pull.
    public UmadP1KefkaPart StartsWith { get; }
    public float StartsAt => UmadP1KefkaParts.FightClock(StartsWith);

    // Tele-trouncing's own rolls, once it starts.
    public UmadP1TeleTrouncingState? TeleTrouncing { get; internal set; }

    internal SimEnemy? Kefka { get; set; }
    // Who holds Double-Trouble Trap now, and where Wave Cannon left its towers, in the order of its targets.
    internal List<PartyRole> TrapHolders { get; } = [];
    internal List<Vector2> Towers { get; } = [];

    public UmadP1KefkaState(Rng rng, UmadP1KefkaStateOverrides overrides)
    {
        var pulse = rng.Fork("umad-p1-pulse-wave").NextBool();
        PulseWave = overrides.PulseWave ?? (pulse ? UmadP1Roles.Dps : UmadP1Roles.Supports);

        var ice = rng.Fork("umad-p1-ice");
        var orbs = new[] { overrides.FirstIceOrb, overrides.SecondIceOrb, overrides.ThirdIceOrb };
        Ice = orbs.Select((orb, i) =>
        {
            var quarters = ice.NextBool();
            var rolled = Orb(ice);
            return new IceRoll(overrides.IceQuarters is { Count: 3 } pinned ? pinned[i] : quarters, orb ?? rolled);
        }).ToList();

        var fire = rng.Fork("umad-p1-fire");
        var rolledFire = fire.NextBool() ? UmadP1Fire.Stack : UmadP1Fire.Spread;
        var rolledFireOrb = Orb(fire);
        var rolledStacks = (fire.NextSupportRole(), fire.NextDpsRole());
        FirstFire = overrides.FirstFire ?? rolledFire;
        FirstFireOrb = overrides.FirstFireOrb ?? rolledFireOrb;
        (FirstFireSupport, FirstFireDps) = overrides.FirstFireStacks ?? rolledStacks;

        var thunder = rng.Fork("umad-p1-thunder");
        var (flipped, offset) = (thunder.NextBool(), thunder.NextInt(2));
        var rolledThunderOrb = Orb(thunder);
        if (overrides.SecondThunder is { } pinnedThunder) (flipped, offset) = pinnedThunder;
        SecondThunder = new ThunderRoll(flipped, offset, overrides.SecondThunderOrb ?? rolledThunderOrb);

        var waveCannon = rng.Fork("umad-p1-wave-cannon");
        var lines = waveCannon.Shuffle(Supports).Take(2).Concat(waveCannon.Shuffle(Dps).Take(2)).ToList();
        WaveCannon = overrides.WaveCannon ?? lines;

        var trap = rng.Fork("umad-p1-trap");
        var holders = (trap.NextSupportRole(), trap.NextDpsRole());
        var passes = new[] { trap.Shuffle(PerRole.All), trap.Shuffle(PerRole.All) };
        (TrapSupport, TrapDps) = overrides.Trap ?? holders;
        TrapPasses = overrides.TrapPasses ?? passes;

        var meteors = rng.Fork("umad-p1-meteors");
        Meteors = new[] { overrides.FirstMeteors, overrides.SecondMeteors }.Select(pick =>
        {
            var rolled = meteors.NextBool() ? UmadP1Roles.Dps : UmadP1Roles.Supports;
            return pick ?? rolled;
        }).ToList();

        var cleaves = rng.Fork("umad-p1-cleaves");
        Cleaves = new[] { overrides.FirstCleave, overrides.SecondCleave }.Select(pick =>
        {
            var rolled = cleaves.NextBool() ? UmadP1Half.West : UmadP1Half.East;
            return pick ?? rolled;
        }).ToList();

        StartsWith = StartFromSetting.Of(overrides.StartFrom, UmadP1KefkaParts.All);
    }

    // Who holds the Trap after `stacks` of them, each shared by the holder's own role.
    public (PartyRole Support, PartyRole Dps) TrapHoldersAfter(int stacks)
    {
        var (support, dps) = (TrapSupport, TrapDps);
        for (var i = 0; i < stacks; i++)
        {
            support = TrapPasses[i].First(seat => !seat.IsDps() && seat != support);
            dps = TrapPasses[i].First(seat => seat.IsDps() && seat != dps);
        }
        return (support, dps);
    }

    public static bool In(UmadP1Roles roles, PartyRole seat) => seat.IsDps() == (roles == UmadP1Roles.Dps);

    public static IReadOnlyList<PartyRole> Seats(UmadP1Roles roles) => roles == UmadP1Roles.Dps ? Dps : Supports;

    public static UmadP1Roles Other(UmadP1Roles roles) => roles == UmadP1Roles.Dps ? UmadP1Roles.Supports : UmadP1Roles.Dps;

    private static UmadOrb Orb(Rng rng) => rng.NextBool() ? UmadOrb.True : UmadOrb.Fake;
}
