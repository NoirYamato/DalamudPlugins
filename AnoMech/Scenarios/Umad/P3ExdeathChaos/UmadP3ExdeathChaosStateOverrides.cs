using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3LimitCut;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

public enum UmadP3Element { Fire, Water }

public enum UmadP3OwnElement { None, Fire, Water }

public enum UmadP3Corner { NorthEast, SouthEast, SouthWest, NorthWest }

// Which of Implosion's pairs of cones goes off first: Chaos's front and back, or his sides.
public enum UmadP3Implosion { FrontAndBack, Sides }

public enum UmadP3Tank { MainTank, OffTank }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UmadP3ExdeathChaosStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public UmadP3ExdeathChaosPart? StartFrom { get; set; }

    // Who has Exdeath until the second Decisive Battle; null is the main tank, or the off tank if the player's main tank
    // is a paladin: a bot tank's job only stands in for one.
    public UmadP3Tank? ExdeathTank { get; set; }

    public UmadP3Corner? WindCrystal { get; set; }
    public UmadP3Element? FirstElement { get; set; }
    public UmadP3OwnElement? OwnElement { get; set; }
    public UmadP3Implosion? Implosion { get; set; }

    // Limit Cut's rows, as its own scenario had them. The first clone's spot goes round from the south by the east.
    public int? FirstClone { get; set; }
    public bool? Clockwise { get; set; }
    public PartyRole? UmbraBait { get; set; }
    public int? OwnNumber { get; set; }
    public Wind? OwnWind { get; set; }
    public ThunderIIIAssignment? LimitCutThunder { get; set; }

    // Black Hole's.
    public int? OwnLine { get; set; }
    public bool? OwnAccretion { get; set; }
    public ThunderIIIAssignment? FirstBlackHoleThunder { get; set; }
    public ThunderIIIAssignment? SecondBlackHoleThunder { get; set; }

    // Whether the fire crystal is to the wind crystal's right, seen from the middle.
    internal bool? FireOnTheRight { get; set; }
    internal (PartyRole Support, PartyRole Dps)? FireHolders { get; set; }
    internal (PartyRole Support, PartyRole Dps)? WaterHolders { get; set; }

    internal UmadP3LimitCutStateOverrides LimitCutPin { get; set; } = new();
    internal UmadP3BlackHoleStateOverrides BlackHolePin { get; set; } = new();

    internal UmadP3LimitCutStateOverrides LimitCut()
    {
        var limitCut = new UmadP3LimitCutStateOverrides
        {
            StartSpot = FirstClone ?? LimitCutPin.StartSpot,
            Clockwise = Clockwise ?? LimitCutPin.Clockwise,
            BossSpot = WindCrystal is { } corner ? SpotOf(corner) : LimitCutPin.BossSpot,
            BaitRole = UmbraBait ?? LimitCutPin.BaitRole,
            Number = LimitCutPin.Number,
            Wind = LimitCutPin.Wind,
        };
        if (OwnNumber is { } number) limitCut.Number = new() { Mine = number };
        if (OwnWind is { } wind) limitCut.Wind = new() { Mine = wind };
        return limitCut;
    }

    internal UmadP3BlackHoleStateOverrides BlackHole()
    {
        var blackHole = new UmadP3BlackHoleStateOverrides
        {
            ImplosionAttack = BlackHolePin.ImplosionAttack,
            MiniBlackHoleInitialAngle = BlackHolePin.MiniBlackHoleInitialAngle,
            MiniBlackHoleChirality = BlackHolePin.MiniBlackHoleChirality,
            StackTargets = BlackHolePin.StackTargets,
            EdictTarget = BlackHolePin.EdictTarget,
            SeatLinesInRoleOrder = BlackHolePin.SeatLinesInRoleOrder,
            LineNumber = BlackHolePin.LineNumber,
            Accretion = BlackHolePin.Accretion,
            FirstSlapAllOnMe = BlackHolePin.FirstSlapAllOnMe,
        };
        BlackHolePin.SlapAttacks.CopyTo(blackHole.SlapAttacks, 0);
        BlackHolePin.KefkaPositions.CopyTo(blackHole.KefkaPositions, 0);
        BlackHolePin.ConeTargets.CopyTo(blackHole.ConeTargets, 0);
        BlackHolePin.BlackHoleDirections.CopyTo(blackHole.BlackHoleDirections, 0);
        if (OwnLine is { } line) blackHole.LineNumber = new() { Mine = line };
        if (OwnAccretion is { } accretion) blackHole.Accretion = new() { Mine = accretion };
        return blackHole;
    }

    private static int SpotOf(UmadP3Corner corner) => corner switch
    {
        UmadP3Corner.NorthEast => 3,
        UmadP3Corner.SouthEast => 1,
        UmadP3Corner.SouthWest => 7,
        UmadP3Corner.NorthWest => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(corner), corner, null),
    };
}
