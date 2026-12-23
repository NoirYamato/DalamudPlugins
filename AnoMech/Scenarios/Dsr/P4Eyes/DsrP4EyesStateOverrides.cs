using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// User-forced rolls for DsrP4EyesState; null leaves a field randomized.
public sealed class DsrP4EyesStateOverrides
{
    // Where the run starts (Start from); null plays the whole phase.
    public DsrP4EyesPart? StartFrom { get; set; }

    // The chain dealt with Hatebound, before anybody trades.
    public PerRoleSetting<DsrP4Chain> FirstChain { get; set; } = new();

    // How many of the tanks and melee are dealt blue: as many pairs have to trade before the orbs. 0 to 4.
    public int? TradesBeforeTheOrbs { get; set; }

    public PartyRole? MarkedForFriendship { get; set; }

    public DsrP4DivePair? FirstDive { get; set; }
    public DsrP4DivePair? SecondDive { get; set; }
    public DsrP4DivePair? ThirdDive { get; set; }
    public DsrP4DivePair? FourthDive { get; set; }

    // Null and true: the right eye's Steep in Rage lands once, and it falls after it. False: it falls during the bar.
    public bool? SteepInRageLands { get; set; }

    // Pins the part for a test, whatever StartFrom says.
    internal DsrP4EyesPart? Parts { get; set; }

    internal DsrP4DivePair?[] Dives => [FirstDive, SecondDive, ThirdDive, FourthDive];

    // Whoever has to be dealt red, every way that keeps to the picks.
    internal static IReadOnlyList<IReadOnlyList<PartyRole>> Deals(IReadOnlyList<(PartyRole Role, DsrP4Chain Chain)> picks, int? trades)
    {
        var deals = new List<IReadOnlyList<PartyRole>>();
        for (var mask = 0; mask < 1 << 8; mask++)
        {
            var reds = PerRole.All.Where(role => (mask & 1 << (int)role) != 0).ToList();
            if (reds.Count != DsrP4EyesState.RedChains) continue;
            if (picks.Any(pick => reds.Contains(pick.Role) != (pick.Chain == DsrP4Chain.Red))) continue;
            if (trades is { } count && reds.Count(DsrP4EyesState.PopsYellow) != DsrP4EyesState.RedChains - Math.Clamp(count, 0, DsrP4EyesState.RedChains)) continue;
            deals.Add(reds);
        }
        return deals;
    }

    // `solo` is the player's own seat where it is known.
    public SettingsConflicts Validate(PartyRole? solo = null)
    {
        var conflicts = new SettingsConflicts();
        IReadOnlyList<(PartyRole Role, DsrP4Chain Chain)> picks;
        if (PerRole.SeatsActive)
        {
            picks = FirstChain.Resolve(PartyRole.MainTank);
            conflicts.AtMost(DsrP4EyesState.RedChains, With(DsrP4Chain.Red), "a red chain");
            conflicts.AtMost(DsrP4EyesState.RedChains, With(DsrP4Chain.Blue), "a blue chain");
        }
        else if (solo is { } seat)
        {
            picks = FirstChain.Resolve(seat);
        }
        else
        {
            return conflicts;
        }
        if (!conflicts.Any && Deals(picks, TradesBeforeTheOrbs).Count == 0)
            conflicts.Add($"with {TradesBeforeTheOrbs} of the tanks and melee dealt blue, the picked chains can't all be dealt.");
        return conflicts;

        List<PartyRole> With(DsrP4Chain chain) => picks.Where(pick => pick.Chain == chain).Select(pick => pick.Role).ToList();
    }
}
