using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P2Forsaken;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

// How the first three Trines lie on the ring: no two side by side, two of them, or all three.
public enum UmadP2TrinePattern { Apart, TwoAndOne, SideBySide }

public enum UmadP2Wing { Left, Right }

public enum UmadP2CloseTank { MainTank, OffTank }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UmadP2ForsakenKefkaStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public UmadP2ForsakenKefkaPart? StartFrom { get; set; }

    // Forsaken's rows, as its own scenario had them.
    public uint? SupportLockon { get; set; }
    public PartyRole? SupportStackRole { get; set; }
    public PartyRole? DpsStackRole { get; set; }

    public UmadP2TrinePattern? TrinePattern { get; set; }
    public UmadP2Wing? Wing { get; set; }
    public UmadP2CloseTank? CloseTank { get; set; }

    // Forsaken's other rolls.
    internal UmadP2ForsakenStateOverrides ForsakenPin { get; set; } = new();

    // The slots of the ring that burst first and then second; the rest burst last, with the middle one.
    internal (IReadOnlyList<int> First, int Second)? Trines { get; set; }
    internal bool? MiddlePointsEast { get; set; }

    internal UmadP2ForsakenStateOverrides Forsaken()
    {
        var forsaken = new UmadP2ForsakenStateOverrides
        {
            NewNorth = ForsakenPin.NewNorth,
            Rotation = ForsakenPin.Rotation,
            SupportLockon = SupportLockon ?? ForsakenPin.SupportLockon,
            SupportStackRole = SupportStackRole ?? ForsakenPin.SupportStackRole,
            DpsStackRole = DpsStackRole ?? ForsakenPin.DpsStackRole,
        };
        ForsakenPin.EndAttacks.CopyTo(forsaken.EndAttacks, 0);
        ForsakenPin.TowerLockons.CopyTo(forsaken.TowerLockons, 0);
        return forsaken;
    }
}
