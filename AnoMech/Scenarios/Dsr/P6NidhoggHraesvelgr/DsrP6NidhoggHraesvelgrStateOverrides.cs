using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P6WrothFlames;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// User-forced rolls for DsrP6NidhoggHraesvelgrState; null leaves a roll random. The rows are flat, a mechanic that comes
// twice having a row for each time.
public sealed class DsrP6NidhoggHraesvelgrStateOverrides
{
    public DsrP6NidhoggHraesvelgrPart? StartFrom { get; set; }

    // Wyrmsbreath: whose mouth glows, and the breath each player's tether brings.
    public DsrP6Glow? FirstGlow { get; set; }
    public DsrP6Glow? SecondGlow { get; set; }
    public PerRoleSetting<DsrP6Breath> FirstTether { get; set; } = new();
    public PerRoleSetting<DsrP6Breath> SecondTether { get; set; } = new();

    public PartyRole? FirstMortalVow { get; set; }

    // Akh Afah: the healer Nidhogg's stack goes to, and the dragon the tether between the two says to hit.
    public PartyRole? FirstNidhoggStack { get; set; }
    public PartyRole? SecondNidhoggStack { get; set; }
    public DsrP6HealthLead? FirstHealthLead { get; set; }
    public DsrP6HealthLead? SecondHealthLead { get; set; }

    // Hallowed Wings: the half the wing strikes, whom the plumes go to, and Nidhogg's lane under the first.
    public DsrP6Half? FirstWing { get; set; }
    public DsrP6Half? SecondWing { get; set; }
    public DsrP6Plumes? FirstPlumes { get; set; }
    public DsrP6Plumes? SecondPlumes { get; set; }
    public DsrP6Side? NidhoggDives { get; set; }
    public DsrP6Half? NidhoggDivesFrom { get; set; }

    // Wroth Flames.
    public PerRoleSetting<WrothFlame> Flame { get; set; } = new();
    public Direction? SecondWave { get; set; }
    public DsrP6Lane? HraesvelgrDives { get; set; }
    public DsrP6Half? HraesvelgrDivesFrom { get; set; }

    // Hot Wing or Hot Tail, after Wroth Flames and under the second Hallowed Wings.
    public DsrP6Band? FirstBand { get; set; }
    public DsrP6Band? SecondBand { get; set; }

    // The last pair of Cauterizes.
    public DsrP6Side? NidhoggDivesLast { get; set; }

    // Headless runs pin the rolls no row shows. Internal, so settings sync, the summary and a kept setup skip them.
    internal PartyRole[]? AkhMornTargets { get; set; }

    // The parts a headless run plays, first to last, whatever Start from says.
    internal (DsrP6NidhoggHraesvelgrPart First, DsrP6NidhoggHraesvelgrPart Last)? Parts { get; set; }

    internal DsrP6NidhoggHraesvelgrPart StartsWith => Parts?.First ?? StartFromSetting.Of(StartFrom, DsrP6NidhoggHraesvelgrParts.All);

    internal DsrP6WrothFlamesStateOverrides WrothFlames(PartyRole atonement) => new()
    {
        Flame = Flame,
        SecondWave = SecondWave,
        CauterizeLane = HraesvelgrDives is { } lane ? (int)lane - 1 : null,
        CauterizeFromNorth = HraesvelgrDivesFrom is { } from ? from == DsrP6Half.North : null,
        HotWing = FirstBand is { } band ? band == DsrP6Band.HotWing : null,
        Atonement = atonement,
    };

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (FirstMortalVow is { } vow && !vow.IsDps()) conflicts.Add("The first Mortal Vow goes to a DPS.");
        if (NotAHealer(FirstNidhoggStack) || NotAHealer(SecondNidhoggStack))
            conflicts.Add("Akh Afah's stacks go to the healers.");
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var (tether, which) in new[] { (FirstTether, "first"), (SecondTether, "second") })
        {
            conflicts.Forbidden(PerRole.All.Where(seat => seat.IsTank() && tether[seat] is not null).ToList(), $"get a tether from the {which} Wyrmsbreath");
            foreach (var breath in new[] { DsrP6Breath.Fire, DsrP6Breath.Ice })
                conflicts.AtMost(3, PerRole.All.Where(seat => !seat.IsTank() && tether[seat] == breath).ToList(),
                    $"{(breath == DsrP6Breath.Fire ? "a fire" : "an ice")} tether from the {which} Wyrmsbreath");
        }
        conflicts.AtMost(4, Wanting(WrothFlame.Spreading), "Spreading Flames");
        conflicts.AtMost(2, Wanting(WrothFlame.Entangled), "Entangled Flames");
        conflicts.AtMost(2, Wanting(WrothFlame.None), "no flame");
        return conflicts;

        List<PartyRole> Wanting(WrothFlame flame) => PerRole.All.Where(seat => Flame[seat] == flame).ToList();
        static bool NotAHealer(PartyRole? seat) => seat is not (null or PartyRole.RegenHealer or PartyRole.ShieldHealer);
    }
}
