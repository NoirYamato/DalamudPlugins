using System.Collections.Generic;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

public static class DsrP7Constants
{
    public static class P7ActionId
    {
        public const uint AlternativeEnd = 0x7438;
        public const uint AkhMornsEdge = 0x6D93;
        public const uint AkhMornsEdgeSwing = 0x6D94;
        public const uint AkhMornsEdgeLastSwing = 0x6D95;
        public const uint AkhMornsEdgeFront = 0x6D96;
        public const uint AkhMornsEdgeRear = 0x6D97;
        public const uint AkhMornsEdgeEmpty = 0x6D98;
        public const uint GigaflaresEdge = 0x6D99;
        public const uint Trinity = 0x6D9E;
        public const uint TrinityDark = 0x6D9F;
        public const uint TrinityLight = 0x6DA0;
        public const uint TrinityNearest = 0x6DA1;
        public const uint MornAfahsEdge = 0x6E2E;

        // The first hit of each tower, on a bar of its own.
        public static readonly IReadOnlyDictionary<DsrP7Corner, uint> AkhMornsEdgeTower = new Dictionary<DsrP7Corner, uint>
        {
            [DsrP7Corner.Rear] = 0x730E, [DsrP7Corner.FrontLeft] = 0x730D, [DsrP7Corner.FrontRight] = 0x730C,
        };
        public static readonly IReadOnlyDictionary<DsrP7Corner, uint> MornAfahsEdgeTower = new Dictionary<DsrP7Corner, uint>
        {
            [DsrP7Corner.Rear] = 0x7311, [DsrP7Corner.FrontLeft] = 0x7310, [DsrP7Corner.FrontRight] = 0x730F,
        };
        // The first, second and third blast; only their bars differ.
        public static readonly uint[] GigaflaresEdgeBlasts = [0x6D9A, 0x6DD2, 0x6DD3];
    }

    public static class P7BNpcBaseId
    {
        public const uint Estinien = 13119;
        public const uint Alphinaud = 13769;
    }

    public static class P7BNpcNameId
    {
        public const uint Estinien = 11312;
        public const uint Alphinaud = 4130;
    }

    public static class P7StatusId
    {
        public const ushort LightResistanceDown = 3135;
        public const ushort DarkResistanceDown = 3136;
    }

    public static class P7BattleTalkId
    {
        public const uint AkhMornsEdge = 32618;
        public const uint GigaflaresEdge = 32619;
        public const uint MornAfahsEdge = 32620;
        public const uint TheDragonKingArises = 32626;
    }

    // The empty track.
    public const ushort NoBgm = 1;

    // The last phase's arena under a storm. UNVERIFIED.
    public const byte TheEndOfTheWorldsWeather = 170;

    // Their CustomizeData bytes.
    public static readonly byte[] EstiniensLooks = [2, 0, 1, 50, 3, 208, 5, 1, 74, 6, 161, 0, 0, 1, 2, 6, 129, 4, 0, 1, 0, 50, 1, 50, 0, 1];
    public static readonly byte[] AlphinaudsLooks = [2, 0, 4, 50, 3, 201, 201, 1, 0, 146, 0, 0, 0, 0, 0, 146, 0, 0, 0, 0, 0, 50, 1, 50, 0, 0];

    // A model state.
    public const byte EstinienKneels = 0x1B;
}
