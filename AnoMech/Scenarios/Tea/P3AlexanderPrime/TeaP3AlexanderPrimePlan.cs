using System;
using System.Collections.Generic;
using System.Linq;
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
//
// Inception, written with him north and mirrored north to south when he stands south. Each orb's player waits beside him
// on the side across from its orb, the two whose orbs spawned west on his right and the two whose orbs spawned east on
// his left, and once the orbs are on their way each takes its red dot on the rim on that side: the one whose orb is
// nearer the north-east or north-west dot, the other the east or west dot. So the orbs cross the arena north of the
// crystals, shrinking, and go off on their players at least 13.5 y apart; the two on the cardinals then step north out of
// the crystals' reach. The other four stand in a box across from him, by the priority MT, OT, H1, H2, M1, M2, R1, R2:
// inner east, outer west, outer east, inner west, so that the True Heart, walking at him, shatters the outer two on its
// first step and the inner two on its fourth; each drops its crystal and runs north. Brute Justice's Flarethrowers go
// off tank, main tank, then the party: the off tank takes the first, the main tank the second, and the six stack beyond
// them for the third. Sacrament: the gold heart flies to where he will stand; the tanks and the Shared
// Sentence stack a quarter turn clockwise of it, everyone else a quarter turn counter-clockwise, so that the Restraining
// Order's pair stand 33 y apart. The healers and the Restraining Order's damage dealer bait the swords from the middle,
// south, north and west of Cruise Chaser, the rest stack 6 y east of him, out of every sword and 12 y from the off tank,
// which baits Super Jump at the east wall. The off tank then takes him north for the second Heat and its spears, its invulnerability up after
// the Heat. UNVERIFIED picks, no source fixing them: every spot and time.
//
// Wormhole: NAUR's moves, the Enumerations by LPDU's priority (EnumerationSpot).
//
// Mega Holy through Divine Judgment: the main tank takes him back for Mega Holy from the uptime layout; everyone stacks
// a yalm round a point by Cruise Chaser, then by Brute Justice once Cruise Chaser falls, then under him once Brute Justice
// does, and the main tank presses its limit break 3 for the last blow, 4.8 s before it. UNVERIFIED picks, upstream's
// spots and times but the press's.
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

    // On the fight's clock: the off tank's invulnerability for the second Heat's spears, after the Heat, which its own
    // mitigation takes.
    public const float SecondSpearsInvulnerabilityAt = 120.0f;
    public static readonly PartyRole TakesTheSecondHeat = OffTank;
    public const float SecondProvokeAt = 109.0f;

    public static readonly PartyRole[] CrystalPriority = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // The k-th orb's player, with him north: beside him while the orbs are tethered, then on its red dot on the rim.
    public static Vector2 OrbHolderBesideHim(int orb) => orb switch
    {
        0 => new(5f, -12f),
        1 => new(6f, -17.5f),
        2 => new(-6f, -17.5f),
        _ => new(-5f, -12f),
    };

    public static Vector2 OrbHolderSpot(int orb) => orb switch
    {
        0 => RedDot(90f),
        1 => RedDot(45f),
        2 => RedDot(315f),
        _ => RedDot(270f),
    };

    // The arena's eight red dots, on the compass from north.
    public const float RedDotsOut = 18.7f;

    public static Vector2 RedDot(float bearing)
    {
        var at = TeaConstants.Geometry.OnCompass(bearing, RedDotsOut);
        return new(at.X, at.Z);
    }

    // Where it stands once its orb has gone off, out of the crystals' reach.
    public static Vector2 OrbHolderOnceItsOrbIsSpent(int orb) => orb switch
    {
        0 => new(13f, -9f),
        3 => new(-13f, -9f),
        _ => OrbHolderSpot(orb),
    };

    // The crystal holders' box across from him, in priority order, and where each runs once it has dropped.
    public static Vector2 CrystalSpot(int slot) => slot switch
    {
        0 => new(5.3f, 7.0f),
        1 => new(-5.3f, 17.6f),
        2 => new(5.3f, 17.6f),
        _ => new(-5.3f, 7.0f),
    };

    public static Vector2 CrystalHolderRunsTo(int slot) => slot switch
    {
        0 => new(3.5f, -14.5f),
        1 => new(-2.0f, -13.5f),
        2 => new(5.0f, -13.0f),
        _ => new(1.5f, -15.0f),
    };

    // The k-th crystal holder by the priority, of `crystalHolders`.
    public static int CrystalSlot(PartyRole seat, IEnumerable<PartyRole> crystalHolders)
        => CrystalPriority.Where(crystalHolders.Contains).ToList().IndexOf(seat);

    // Brute Justice's Flarethrowers, with him north: the first tank 6 y south-east of Brute Justice, the second 9.5 y east,
    // and the six beyond them on a line 58 degrees north of east, so that each cone keeps 10 degrees off the others' players.
    public static readonly Vector2 FirstFlameSpot = new(-18.06f, 4.91f);
    public static readonly Vector2 SecondFlameSpot = new(-12f, 0f);

    public static readonly PartyRole TakesTheFirstFlame = OffTank;
    public static readonly PartyRole TakesTheSecondFlame = MainTank;

    public static Vector2 ThirdFlameSpot(PartyRole seat)
    {
        var (row, side) = seat switch
        {
            RegenHealer => (0, 1f),
            ShieldHealer => (0, -1f),
            MeleeDpsA => (1, 1f),
            MeleeDpsB => (1, -1f),
            PhysRangedDps => (2, 1f),
            _ => (2, -1f),
        };
        var along = new Vector2(MathF.Cos(ThirdFlameBearing), MathF.Sin(ThirdFlameBearing));
        var across = new Vector2(-along.Y, along.X);
        return BruteJusticeForInception + along * (11.6f + 0.8f * row) + across * (0.5f * side);
    }

    private static readonly Vector2 BruteJusticeForInception = new(-TeaP3Constants.P3Geometry.InceptionRadius, 0f);
    private static readonly float ThirdFlameBearing = -58f * MathF.PI / 180f;

    // Everyone waits round the middle through Inception's bar, each on its own spot a yalm out.
    public static Vector2 InceptionClumpSpot(PartyRole seat)
    {
        var bearing = Array.IndexOf(CrystalPriority, seat) * 45f;
        var at = TeaConstants.Geometry.OnCompass(bearing, 1.0f);
        return new(at.X, at.Z);
    }

    // Sacrament from `bearing`: the tanks and the Shared Sentence a quarter turn clockwise of it, 16.5 y out, the tanks
    // 1.2 y either side of the Shared Sentence along his line; everyone else as far the other way.
    public static Vector2 SacramentSide(PartyRole seat, bool withTheSharedSentence, float bearing)
    {
        var side = TeaConstants.Geometry.OnCompass(bearing + (withTheSharedSentence ? 90f : -90f), 16.5f);
        var alongHisLine = TeaConstants.Geometry.OnCompass(bearing, 1.2f);
        var at = seat switch
        {
            MainTank => side + alongHisLine,
            OffTank => side - alongHisLine,
            _ => side,
        };
        return new(at.X, at.Z);
    }

    // The swords and Super Jump, whatever side he took: the healers and the Restraining Order's damage dealer nearest
    // Cruise Chaser, the main tank, the Shared Sentence and the Aggravated Assaults east of him between the swords, the off
    // tank at the east wall.
    public static Vector2 SwordSpot(PartyRole seat, bool restrainingOrder) => seat switch
    {
        RegenHealer => new(0f, 2.5f),
        ShieldHealer => new(0f, -3.0f),
        OffTank => new(18.5f, 0f),
        _ when restrainingOrder => new(-3.5f, 0f),
        _ => new Vector2(6f, 0f) + StackOffset(seat),
    };

    private static Vector2 StackOffset(PartyRole seat) => seat switch
    {
        MainTank => new(0f, -0.5f),
        MeleeDpsA => new(-0.5f, 0f),
        MeleeDpsB => new(0.5f, 0f),
        PhysRangedDps => new(0f, 0.5f),
        _ => new(0f, 0f),
    };

    // The Enumerations by LPDU's priority: marked M1 or R1 east beside the tanks, marked M2 or R2 west beside the healers,
    // and of two marked on one side the melee goes to the other; the unmarked damage dealers wait north, as NAUR has them.
    public static Vector2 EnumerationSpot(PartyRole seat, IReadOnlyList<PartyRole> marked)
    {
        var east = TheMarkedWhoJoinsTheTanks(marked);
        var west = marked.First(other => other != east);
        var free = DamageDealers.Except(marked).ToList();
        PartyRole[] order = [east, MainTank, OffTank, west, RegenHealer, ShieldHealer, free[0], free[1]];
        return EnumerationSpots[Array.IndexOf(order, seat)];
    }

    private static readonly Vector2[] EnumerationSpots =
    [
        new(4.4f, -0.3f), new(5.2f, 0.5f), new(5.2f, -1.1f),
        new(-5.2f, -0.3f), new(-6.0f, 0.5f), new(-6.0f, -1.1f),
        new(0f, -6.0f), new(-0.8f, -7.4f),
    ];

    private static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static PartyRole TheMarkedWhoJoinsTheTanks(IReadOnlyList<PartyRole> marked)
    {
        var meleeOneOrRangedOne = marked.Where(seat => seat is MeleeDpsA or PhysRangedDps).ToList();
        if (meleeOneOrRangedOne.Count == 1) return meleeOneOrRangedOne[0];
        var theMeleeSwitchesSides = marked.Single(seat => seat is MeleeDpsA or MeleeDpsB);
        return meleeOneOrRangedOne.Count == 2 ? marked.Single(seat => seat != theMeleeSwitchesSides) : theMeleeSwitchesSides;
    }

    // On the fight's clock: the main tank's Provoke for Mega Holy, and its limit break 3 for Divine Judgment's last blow.
    public const float JudgmentProvokeAt = 186.65f;
    public static readonly PartyRole TakesHimForMegaHoly = MainTank;
    public const float TankLimitBreak3At = 263.54f;
    public static readonly PartyRole PressesTheTankLimitBreak3 = MainTank;

    public static readonly Vector2 AddStackByCruiseChaser = new(2.5f, 6.6f);
    public static readonly Vector2 AddStackByBruteJustice = new(-1.5f, 6.1f);
    public static readonly Vector2 AddStackUnderHim = new(0f, -3f);

    // Each seat on its own bearing round `centre`, under a yalm out.
    public static Vector2 AddStackSpot(PartyRole seat, Vector2 centre)
    {
        var at = TeaConstants.Geometry.OnCompass(45f * (int)seat, 0.9f);
        return centre + new Vector2(at.X, at.Z);
    }

    // Him back in the middle: the off tank north, the main tank east, everyone else as before.
    public static Vector2 SecondUptimeSpot(PartyRole seat) => seat switch
    {
        MainTank => UptimeSpot(OffTank),
        OffTank => UptimeSpot(MainTank),
        _ => UptimeSpot(seat),
    };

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
