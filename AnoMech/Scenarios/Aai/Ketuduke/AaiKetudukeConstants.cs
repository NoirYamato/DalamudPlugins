using System;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public static class AaiKetudukeConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Ketuduke = 0x40A3;
        public const uint Orb = 0x40A4;
        public const uint Block = 0x40A5;
        public const uint FreeBubble = 0x40A6;
        public const uint BlownBubble = 0x40A7;
        public const uint Snake = 0x40A8;
        public const uint WindsNumber = 0x40B2;
        public const uint Helper = 9020;
    }

    public static class BNpcNameId
    {
        public const uint Ketuduke = 12605;
        public const uint SpringCrystal = 12607;
        public const uint FreeBubble = 12608;
        public const uint BlownBubble = 12609;
        public const uint Snake = 12539;
    }

    public static class EObjId
    {
        public const uint StrewnBubbles = 0x1EB936;
        public const uint BubbleBlower = 0x1EB937;
    }

    public static class ActionId
    {
        public const uint ToTheMiddle = 35447;
        public const uint FreeBubbleTakesHold = 35458;
        public const uint FreeBubbleLifts = 35459;
        public const uint Attack = 35495;
        public const uint SpringCrystals = 35496;
        public const uint BubbleNet = 35501;
        public const uint FlukeTyphoon = 35503;
        public const uint FlukeTyphoonBlows = 35504;
        public const uint FlukeGale = 35505;
        public const uint FirstGale = 35506;
        public const uint SecondGale = 35507;
        public const uint Hydrofall = 35508;
        public const uint HydrofallWithoutABar = 35509;
        public const uint HydrofallTarget = 35510;
        public const uint Hydrobullet = 35512;
        public const uint HydrobulletTarget = 35513;
        public const uint StrewnBubbles = 35515;
        public const uint BlowingBubbles = 35517;
        public const uint BlownBubbleTakesHold = 35518;
        public const uint BlownBubbleLifts = 35519;
        public const uint AngrySeas = 35520;
        public const uint Roar = 35524;
        public const uint BubbleNetOverTheSnakes = 35525;
        public const uint Updraft = 35527;
        public const uint UpdraftLifts = 35528;
        public const uint SnakesOwnBar = 35530;
        public const uint Hydrobomb = 35536;
        public const uint TidalRoar = 35540;
        public const uint OrbLands = 35545;
        public const uint BlockLands = 35546;
        public const uint OrbBursts = 35547;
        public const uint BlockBursts = 35548;
        public const uint BubbleNetHit = 35549;
        public const uint HydrofallStack = 35550;
        public const uint HydrobulletSpread = 35551;
        public const uint SphereShatter = 35552;
        public const uint AngrySeasHit = 35553;
        public const uint Burst = 35554;
        public const uint BigBurst = 35555;
        public const uint BubbleNetOverTheSnakesHit = 35556;
        public const uint LashingsOnTheFloor = 35557;
        public const uint LashingsInTheAir = 35558;
        public const uint RecedingTwintides = 35559;
        public const uint NearTide = 35560;
        public const uint EncroachingTwintides = 35561;
        public const uint FarTide = 35562;
        public const uint HydrobombPuddle = 35563;
        public const uint TidalRoarHit = 35565;
        public const uint HydrobulletWithoutABar = 35949;
    }

    public static class StatusId
    {
        // How whoever is in a bubble hangs in the air.
        public const ushort Afloat = 2056;
        public const ushort HeldInTheBubble = 2518;
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort Dropsy = 2950;
        public const ushort BubbleWeave = 3743;
        public const ushort BubbleNet = 3744;
        // On a crystal, an orb or a snake.
        public const ushort InABubble = 3745;
        public const ushort HydrofallTarget = 3747;
        public const ushort HydrobulletTarget = 3748;
        public const ushort FoamyFetters = 3788;
        public const ushort Bind = 3789;
    }

    public static class StatusParam
    {
        public const ushort BubbleNet = 100;
        public const ushort InABubble = 200;
        public const ushort PlayerAfloat = 637;
        public const ushort SnakeAfloat = 468;
    }

    public static class LockonId
    {
        public const uint FirstWind = 336;
        public const uint SecondWind = 337;
    }

    // UNVERIFIED: the tower going.
    public static class MapEffect
    {
        public const uint TowerAppears = 0x00020001;
        public const uint TowerGoes = 0x00080004;
    }

    public static class Geometry
    {
        public const float South = 0f, East = MathF.PI / 2f, North = MathF.PI, West = -MathF.PI / 2f;
        public const float Wall = 20f;
        public const float AWindBlows = 20f, TheSeasPush = 12f;
        public const float SnakesStandOut = 10f;

        // UNVERIFIED: how near the middle of a bubble a player has to be for it to take hold.
        public const float ABubbleTakesWithin = 3.5f;

        // In the order of the arena's own slots for them, from 0.
        public static readonly Vector2[] Towers = [new(-10f, -15f), new(-14f, 0f), new(-10f, 15f), new(10f, -15f), new(14f, 0f), new(10f, 15f)];
    }
}
