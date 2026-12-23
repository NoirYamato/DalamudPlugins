using System.Numerics;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

public static class DsrP4Constants
{
    // Compass: -Z is north, +X east.
    public static class P4Geometry
    {
        // The left eye, red, goes out east; the right one, blue, west.
        public static readonly Vector3 LeftEyeBegins = new(2f, 0f, 0f);
        public static readonly Vector3 RightEyeBegins = new(-2f, 0f, 0f);
        public static readonly Vector3 LeftEye = new(10f, 0f, 0f);
        public static readonly Vector3 RightEye = new(-10f, 0f, 0f);
        public static readonly Vector3 Haurchefant = new(-3f, 0f, 2f);
        public static readonly Vector3 Ysayle = new(3f, 0f, 2f);
        // Where Alphinaud takes the blessing, and where he fights from.
        public static readonly Vector3 AlphinaudBlessed = new(0f, 0f, 10f);
        public static readonly Vector3 Alphinaud = new(7f, 0f, 8f);
        public static readonly Vector3[] YellowOrbs = [new(17f, 0f, 0f), new(-17f, 0f, 0f)];
        public static readonly Vector3[] BlueOrbs = [new(-10f, 0f, -7f), new(10f, 0f, -7f), new(10f, 0f, 7f), new(-10f, 0f, 7f)];
        public static readonly Vector3 ParkedClone = new(23f, 0f, 4f);

        public const float EyesMoveSpeed = 5.2f;
        public const float AlphinaudRuns = 6f;
        public const float BlessingRadius = 5f;
        public const float OrbRadius = 6f;
        // As it appears.
        public const float OrbHitboxRadius = 1f;
        public const float DiveRadius = 4f;
    }

    public static class P4BNpcBaseId
    {
        public const uint LeftEye = 12609;
        public const uint RightEye = 12610;
        public const uint Estinien = 13119;
        public const uint Alphinaud = 13769;
        public const uint Haurchefant = 13117;
        public const uint Ysayle = 13118;
        public const uint YellowOrb = 12608;
        public const uint BlueOrb = 12607;
        // Of the enrage.
        public const uint NidhoggRisen = 12615;
    }

    public static class P4BNpcNameId
    {
        public const uint LeftEye = 11317;
        public const uint RightEye = 11318;
        public const uint Estinien = 11312;
        public const uint Alphinaud = 4130;
        public const uint Haurchefant = 1455;
        public const uint Ysayle = 11313;
        public const uint TheGildedPrice = 11316;
        public const uint TheAzurePrice = 11315;
    }

    public static class P4ActionId
    {
        public const uint EyesMoveOut = 0x717A;
        public const uint SoulOfFriendship = 0x68C5;
        public const uint SoulOfDevotion = 0x68C6;
        // Alphinaud's, two with a bar and one without.
        public const uint RuinFirst = 0x63F0;
        public const uint RuinSecond = 0x63F1;
        public const uint RuinInstant = 0x63F2;
        public const uint Resentment = 0x68BA;
        public const uint EyesAutoAttack = 0x68BB;
        public const uint SteepInRage = 0x68BD;
        public const uint Hatebound = 0x68BE;
        public const uint FlareStar = 0x68BF;
        public const uint FlareStarFailed = 0x68C0;
        public const uint FlareNova = 0x68C1;
        public const uint FlareNovaFailed = 0x68C2;
        public const uint MirageDive = 0x68C3;
        public const uint MirageDiveHit = 0x68C4;
        public const uint CreepingShadows = 0x68C7;
        public const uint RevengeOfTheHorde = 0x6722;
    }

    public static class P4StatusId
    {
        // Lets its holder hurt the right eye, and the left.
        public const ushort SoulOfFriendship = 2748;
        public const ushort SoulOfDevotion = 2749;
        // The red chain, to the left eye, and the blue one, to the right.
        public const ushort Clawbound = 2775;
        public const ushort Fangbound = 2776;
        public const ushort BoundAndDetermined = 2777;
        public const ushort PiercingResistanceDown = 3131;
    }

    public static class P4Duration
    {
        public const float Soul = 90f;
        public const float Bleeding = 6f;
        public const float FireResistanceDown = 12f;
        public const float PiercingResistanceDown = 13f;
        public const float BoundAndDetermined = 3f;
    }

    public static class P4TetherId
    {
        public const ushort Blessing = 12;
        public const ushort LeftEyeToEstinien = 178;
        public const ushort RightEyeToEstinien = 179;
        public const ushort Fangbound = 51;
        public const ushort Clawbound = 52;
    }

    public static class P4LockonId
    {
        public const uint Friendship = 286;
        public const uint Devotion = 287;
    }

    public static class P4TimelineId
    {
        public const ushort BoundOnesAppear = 7750;
        public const ushort AlliesAppear = 7756;
        public const ushort EstinienFreed = 4580;
        public const ushort AlphinaudAsTheEyesFall = 8956;
        public const ushort NidhoggRises = 4562;
    }

    public static class P4ModelState
    {
        public const byte EyesAtFirst = 28;
        public const byte EstinienAtFirst = 5;
        public const byte EstinienInPain = 0x1B;
        public const byte AlphinaudAtTheEnd = 0x0C;
    }

    public static class P4YellId
    {
        public const uint Estinien = 13590;
        public const uint Scream = 13592;
        public const uint OneLastFavor = 13593;
        public const uint FinishMe = 13594;
        public const uint BeastSubdued = 13595;
    }

    public static class P4BattleTalkId
    {
        public const uint UndoneByMortalWill = 32602;
        public const uint NidhoggRises = 32614;
    }

    public static class P4BgmId
    {
        public const ushort Silence = 1;
        public const ushort Enrage = 927;
    }

    // "Nidhogg's Influence", in ten thousandths.
    public static class P4Gauge
    {
        public const uint Category = 0x8000000C;
        // UNVERIFIED which sheet the row is of.
        public const uint Row = 0x35;
        public const uint EachSecond = 138;
        public const uint LastButFull = 9900;
        public const uint Full = 10000;
        public const uint Gone = 0xFFFFFFFF;
    }

    // Lying in the background to the south since P3.
    public static class P4MapEffect
    {
        public const byte Hraesvelgr = 8;
        public const uint IsThere = 0x00010001;
    }

    // How many times its size an orb is as it grows.
    public static class P4OrbScale
    {
        public const float AsItAppears = 1f;
        public const float Grown = 1.5f;
        public const float FullyGrown = 2f;
    }
}
