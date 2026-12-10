using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

// What LPDU's strat asks of each seat where the fight leaves a choice, which the strat and the scripted humans read.
//
// Temporal Stasis, from Alninio's guide's board: House Arrest always east, beside whichever robot stands there, and the
// seats with no future always west; Restraining Order's support east and its damage dealer west; the Aggravated
// Assaults behind Brute Justice, beyond everyone his cones go at. Each pair stands north and south of its robot, the
// support north. So the three closest to Cruise Chaser and the two closest to Brute Justice are each a seat his cones
// may take once, and each cone points away from everyone else. UNVERIFIED picks, no source fixing them: every spot's
// distance, read off the board, and the robots' 8.5 y.
//
// The first Chastening Heat and its spears: the main tank holds him north and takes them all under its invulnerability.
public static class TeaP3AlexanderPrimePlan
{
    public const float HouseArrestOffItsRobot = 2.0f;
    public const float NothingOffItsRobot = 3.5f;

    // On the fight's clock: the main tank's invulnerability for the first Heat and its three spears.
    public const float FirstHeatsInvulnerabilityAt = 28.5f;
    public static readonly PartyRole TakesTheFirstHeat = MainTank;

    public static Vector2 StasisSpot(TeaP3StasisDebuff debuff, bool damageDealer, bool bruteJusticeWest)
    {
        var robot = TeaP3Constants.P3Geometry.RobotsOutForTheStasis;
        var northOrSouth = damageDealer ? 1f : -1f;
        var bruteJustice = bruteJusticeWest ? -1f : 1f;
        return debuff switch
        {
            TeaP3StasisDebuff.HouseArrest => new(robot, northOrSouth * HouseArrestOffItsRobot),
            TeaP3StasisDebuff.Nothing => new(-robot, northOrSouth * NothingOffItsRobot),
            TeaP3StasisDebuff.AggravatedAssault => damageDealer ? new(bruteJustice * 17f, -2.5f) : new(bruteJustice * 18f, 2.5f),
            _ => (damageDealer, bruteJusticeWest) switch
            {
                (false, true) => new(14f, 0f),
                (true, true) => new(-19f, 0f),
                (false, false) => new(19.2f, 0f),
                _ => new(-12.2f, 0f),
            },
        };
    }

    // Him in the middle from his warp in on: the main tank north, the off tank east, everyone else south.
    public static Vector2 UptimeSpot(PartyRole seat) => seat switch
    {
        MainTank => new(-0.2f, -10.3f),
        OffTank => new(8.2f, -1.2f),
        RegenHealer => new(0.6f, 3.9f),
        ShieldHealer => new(2.1f, 7.8f),
        MeleeDpsA => new(-3.1f, 3.1f),
        MeleeDpsB => new(3.8f, 3.1f),
        PhysRangedDps => new(5.6f, 5.6f),
        _ => new(-3.4f, 7.1f),
    };

    // Where everyone waits for Temporal Stasis, south of him.
    public static Vector2 StartSpot(PartyRole seat) => seat switch
    {
        MainTank => new(-1.2f, 0.4f),
        OffTank => new(1.2f, 0.4f),
        RegenHealer => new(-1.2f, 3.6f),
        ShieldHealer => new(1.2f, 3.6f),
        MeleeDpsA => new(-2.2f, 2.0f),
        MeleeDpsB => new(2.2f, 2.0f),
        PhysRangedDps => new(0.8f, 1.6f),
        _ => new(-0.8f, 1.6f),
    };
}
