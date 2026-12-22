using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Ucob;

public class UcobConstants
{
    public const byte Level = 70;

    // The content director (InstanceContent 30057), which retail's EObjs answer to.
    public const uint DirectorEventId = 0x80037569;

    public static class Geometry
    {
        // The edge moves between phases: earlier phases stop knockbacks at ~24.5.
        public const float P5ArenaRadius = 21.8f;

        // Where Twintania waits for the pull, north of the middle.
        public static readonly Vector3 TwintaniaBeforeThePull = new(0f, 0f, -15f);

        // A neurolink reaches about 3 y from its centre; an oviform hatches on a player about 2.7 y from it.
        // UNVERIFIED: a twister's touch and a Liquid Hell puddle's reach.
        public const float NeurolinkRadius = 3f;
        public const float TwisterTouch = 1.5f;
        public const float LiquidHellPuddleRadius = 2.5f;
        public const float OviformSetOffWithin = 2.7f;

        // Nael's phase: whoever is knocked or walks past this dies at the wall (Damage Down, then death).
        public const float P2WallRadius = 22.5f;
        // Nael's dragons wait on five of the eight rim spots, 0 north and clockwise by 45 degrees.
        public const float DragonRimRadius = 23.8f;

        // Bahamut Prime's phase: the trio's rim spots, 0 north and clockwise by 45 degrees. Quickmarch's line stands nearer.
        public const float P3RimRadius = 24f;
        public const float QuickmarchRimRadius = 22f;
        // Fellruin's bosses stand 10 y out towards the three neurolinks.
        public const float FellruinLinkRadius = 10f;

        public const float TwintaniaSpeed = 4.92f;
        public const float OviformSpeed = 4.1f;
    }

    // "Neurolinks + Dives": A/B/C the neurolink triangle, D/2/3 the divebomb baits, 1 the middle, 4 north.
    public static IReadOnlyList<Waymark> NeurolinksAndDivesWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3( -7.426f, 0f,  -4.275f)),
        new(WaymarkSlot.B,     new Vector3(  7.371f, 0f,  -4.194f)),
        new(WaymarkSlot.C,     new Vector3(  0.053f, 0f,   9.175f)),
        new(WaymarkSlot.D,     new Vector3( 19.336f, 0f,  -7.212f)),
        new(WaymarkSlot.One,   new Vector3(  0.171f, 0f,   0.210f)),
        new(WaymarkSlot.Two,   new Vector3(  6.693f, 0f,  20.060f)),
        new(WaymarkSlot.Three, new Vector3(-18.469f, 0f,   8.431f)),
        new(WaymarkSlot.Four,  new Vector3(  0.263f, 0f,  -7.805f)),
    ];

    // "Aether Markers": A/B/C on the rim, D and 1-4 inside. Scenario-local == world here,
    // since the arena centre is the zone origin.
    public static IReadOnlyList<Waymark> AetherWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3( 20.986f, 0f, -11.020f)),
        new(WaymarkSlot.B,     new Vector3(  9.315f, 0f,  21.971f)),
        new(WaymarkSlot.C,     new Vector3(-19.999f, 0f,  11.772f)),
        new(WaymarkSlot.D,     new Vector3(      0f, 0f,   9.000f)),
        new(WaymarkSlot.One,   new Vector3(      0f, 0f,  -8.000f)),
        new(WaymarkSlot.Two,   new Vector3( -8.000f, 0f,   5.000f)),
        new(WaymarkSlot.Three, new Vector3(  8.000f, 0f,   5.000f)),
        new(WaymarkSlot.Four,  new Vector3(      0f, 0f,   0.000f)),
    ];

    // The arena's SharedGroup EObjs (UcobZone), by the layout each binds to; the pieces are only
    // bound, never played.
    public class ArenaLayoutId
    {
        public const uint DeathWall = 0x6C7D48;
        public const uint P5Arena = 0x6D0C52;
        public const uint Piece1 = 0x6C641C;
        public const uint Piece2 = 0x6C0E8A;
        public const uint Piece3 = 0x6C0D4C;
        public const uint Piece4 = 0x6C0D4B;
    }

    public class BNpcBaseId
    {
        public const uint Twintania = 0x1FDF;
        public const uint Oviform = 0x1FE0;
        public const uint Nael = 0x1FE1;
        public const uint NaelGeminus = 0x1FE2;
        public const uint Firehorn = 0x1FE3;
        public const uint Iceclaw = 0x1FE4;
        public const uint Thunderwing = 0x1FE5;
        public const uint TailOfDarkness = 0x1FE6;
        public const uint FangOfLight = 0x1FE7;
        public const uint BahamutPrime = 0x1FE8;
        // The fight's generic invisible caster (x42 in the instance): AOE source for
        // everything the boss doesn't cast from its own body.
        public const uint Helper = 0x18D6;
    }

    // ActionTimeline rows the bosses play beside Core's warps (Twintania takes the warps' 2s, Nael and Bahamut the plain).
    public static class TimelineId
    {
        public const ushort ArmourBreaks = 148;                     // battle/partsbreak, Twintania as she drops a neurolink
        public const ushort SpecialDepop = 143;                     // specialpop/specialdepop, the dragons leaving after P2
        public const ushort BahamutArrives = 4561;                  // mon_sp/show/mon_sp001, P3's start
        public const ushort BahamutShows = 4562;                    // mon_sp/show/mon_sp002, Golden Bahamut's arrival
        public const ushort BahamutGoesUp = 3216;                   // mon_sp016, after Grand Octet
        public const ushort BahamutComesDown = 3217;                // mon_sp017, as Golden Bahamut takes over
    }

    public static class ModelCharaId
    {
        // The helper's own model, which is never drawn. Nael Geminus's and Twintania's rows carry their bosses' models,
        // and a hidden caster spawned with those stands drawn where it waits (a second Nael on Bahamut in P3).
        public const uint Unseen = 480;
    }

    public class BNpcNameId
    {
        public const uint Twintania = 1482;
        public const uint Oviform = 2210;
        public const uint Nael = 2612;
        public const uint Ragnarok = 2618;
        public const uint NaelGeminus = 2628;
        public const uint Firehorn = 2630;
        public const uint Iceclaw = 2631;
        public const uint Thunderwing = 2632;
        public const uint FangOfLight = 6957;
        public const uint TailOfDarkness = 6958;
        public const uint BahamutPrime = 3210;
        public const uint TeraflareCount = 2664;
    }

    public class BNpcLayoutId
    {
        public const uint BahamutPrime = 0x6BDC32;
    }

    public class StatusId
    {
        public const ushort Doom = 210;
        public const ushort Paralysis = 216;
        public const ushort Burns = 250;
        public const ushort DamageUp = 290;
        public const ushort Neurolink = 344;
        // Twintania's own, from about 2.9 s after the pull until she leaves.
        public const ushort TwintaniaNeurolink = 627;
        public const ushort Firescorched = 464;
        public const ushort Icebitten = 465;
        public const ushort Thunderstruck = 466;
        public const ushort Bleeding = 642;
        public const ushort SlashingResistanceDownII = 1272;
        public const ushort PiercingResistanceDownII = 1435;
        public const ushort ManaHypersensitivity = 1434;
        public const ushort EarthResistanceDownII = 1053;
        public const ushort LohsDaih = 1437;
        public const ushort PhoenixsBlessing = 1436;
    }

    public class EObjId
    {
        public const uint LiquidHell = 0x1E88FE;
        public const uint Neurolink = 0x1E88FF;
        public const uint Twister = 0x1E8910;
        public const uint Hypernova = 0x1E91C1;
        public const uint LightPatch = 0x1E91D4;
        // Left where an Earth Shaker's target stood a second after it lands; it does nothing.
        public const uint EarthShaker = 0x1E9663;
    }

    public class TetherId
    {
        public const ushort Fireball = 0x5;
        // P3: a player to Bahamut Prime, whoever steps into it takes it, until Tempest Wing lands on its holder.
        public const ushort TempestWing = 0x4;
        // P4: Twintania and Nael to Bahamut Prime before his favour; every player to Nael as she falls.
        public const ushort ToBahamutPrime = 0x43;
        public const ushort NaelsFall = 0x13;
    }

    // InstanceContentTextData rows: Nael's two, then the count to the Teraflare, under a name that is blank.
    public class BattleTalkId
    {
        public const uint StandGuard = 0x46B4;     // before Bahamut Prime's favour: she and Twintania stand guard for him
        public const uint OnYourKnees = 0x46B5;    // as she falls, ordering the party to its knees
        public const uint TenSecondsToTeraflare = 0x46B6;
        public const uint FiveSecondsToTeraflare = 0x46B7;
        public const uint FourSecondsToTeraflare = 0x46B8;
        public const uint ThreeSeconds = 0x46B9;
        public const uint TwoSeconds = 0x46BA;
        public const uint OneSecond = 0x46BB;
    }

    public class LockonId
    {
        public const uint Fireball = 0x75;
        public const uint Hatch = 0x76;
        public const uint Divebomb = 0x14;
        public const uint MegaflareStack = 0x27;
        public const uint EarthShaker = 0x28;
        public const uint MegaflareDive = 0x29;
        public const uint TwistingDive = 0x2A;
        public const uint LunarDive = 0x77;
    }

    // Lohs Daih is a Transfiguration status: its param is the Transformation row the boss
    // takes on, not a stack count (param 1 turns him into a toad).
    public const int LohsDaihTransformation = 73;

    public class ActionId
    {
        public const uint TwintaniaAutoAttack = 9895; // 0x26A7, unnamed, the auto-attack category, slashing
        public const uint Plummet = 9896;        // 0x26A8, Twintania, instant, 8 y cone past her hitbox on her target
        public const uint DeathSentence = 9897;  // 0x26A9, Twintania, 4.0s cast on her target
        public const uint Twister = 9898;        // 0x26AA, Twintania, 2.0s cast, no area of its own
        public const uint TwisterSetOff = 9899;  // 0x26AB, helper on a twister, 8 y round it
        public const uint Fireball = 9900;       // 0x26AC, Twintania, instant, 4 y circle on its target
        public const uint LiquidHell = 9901;     // 0x26AD, Twintania, instant, on its target
        public const uint Generate = 9902;       // 0x26AE, Twintania, 3.0s cast on the hatch's target
        public const uint Hatch = 9903;          // 0x26AF, oviform, 8 y circle on who sets it off
        public const uint DeepHatch = 9904;      // 0x26B0, helper, 80 y
        public const uint TwinFury = 9907;       // 0x26B3, Twintania, 3.0s cast on herself, no area of its own
        public const uint NaelAutoAttack = 9908;    // 0x26B4, unnamed, the auto-attack category
        public const uint BahamutsClaw = 9909;      // 0x26B5, Nael, instant, on her target
        public const uint Ravensbeak = 9910;        // 0x26B6, Nael, 4.0s cast on her target
        public const uint HeavensfallBar = 9911;    // 0x26B7, 3.0s cast, no area of its own
        public const uint Heavensfall = 9912;       // 0x26B8, Ragnarok, instant, 80 y round it
        public const uint ThermionicBurst = 9913;   // 0x26B9, Ragnarok, 3.0s cast, 24 y cone
        public const uint Megaflare = 9914;         // 0x26BA
        public const uint IronChariot = 9915;       // 0x26BB, Nael, instant, 6 y round her
        public const uint LunarDynamo = 9916;       // 0x26BC, Nael, instant, donut out to 22 y
        public const uint ThermionicBeam = 9917;    // 0x26BD, Nael, instant, 4 y circle on its target
        public const uint RavenDive = 9918;         // 0x26BE, Nael, instant, 3 y circle on its target
        public const uint Hypernova = 9919;         // 0x26BF, Nael, instant, 5 y circle at a spot
        public const uint MeteorStream = 9920;      // 0x26C0, Nael Geminus, instant, 4 y circle on its target
        public const uint DalamudDive = 9921;       // 0x26C1, Nael, instant, 5 y circle at a spot
        public const uint BahamutsFavor = 9922;     // 0x26C2, Nael, 3.0s cast on herself
        public const uint NaelFireball = 9925;      // 0x26C5, Firehorn, instant, 4 y circle on its target
        public const uint Iceball = 9926;           // 0x26C6, Iceclaw, instant, on its target
        public const uint ChainLightning = 9927;    // 0x26C7, Thunderwing, instant
        public const uint ChainLightningBurst = 9928; // 0x26C8, helper, instant, 5 y round a marked player
        public const uint Deathstorm = 9929;        // 0x26C9, Tail of Darkness, instant
        public const uint WingsOfSalvation = 9930;  // 0x26CA, Fang of Light, 3.0s cast, 4 y circle at a spot
        public const uint CauterizeFirst = 9931;    // 0x26CB-0x26CF, one per dragon, 4.0s cast, 48 y by 20 y line
        public const uint AethericProfusion = 9905; // 0x26B1, Twintania, 5.0s cast, 80 y round her
        public const uint TwistingDive = 9906;      // 0x26B2, Twintania, 4.0s cast, 60 y by 8 y line
        public const uint LunarDive = 9923;         // 0x26C3, Nael, 4.0s cast, 60 y by 8 y line
        public const uint AutoAttack = 9936;        // 0x26D0, Bahamut Prime's
        public const uint SeventhUmbralEra = 9937;  // 0x26D1, helper, instant, 80 y round it
        public const uint CalamitousFlame = 9938;   // 0x26D2, helper, instant, 80 y round it
        public const uint CalamitousBlaze = 9939;   // 0x26D3, helper, instant, 80 y round it
        public const uint FlareBreath = 9940;       // 0x26D4, Bahamut Prime, instant, 25 y cone on his target
        public const uint Flatten = 9941;           // 0x26D5, Bahamut Prime, 4.0s cast on his target
        public const uint Gigaflare = 9942;         // 0x26D6, Bahamut Prime, 6.0s cast, 80 y round him
        public const uint TempestWing = 9943;       // 0x26D7, Bahamut Prime, instant, on the tethers' holders
        public const uint TempestWingBlast = 9944;  // 0x26D8, helper, instant, 5 y round a holder
        public const uint EarthShaker = 9945;       // 0x26D9, Bahamut Prime, instant, on himself
        public const uint EarthShakerCone = 9946;   // 0x26DA, helper, instant, 60 y cone
        public const uint MegaflareSpread = 9948;   // 0x26DC, helper, instant, 5 y circle on its target
        public const uint MegaflarePuddle = 9949;   // 0x26DD, helper, 3.0s cast, 6 y circle at a spot
        public const uint MegaflareStack = 9950;    // 0x26DE, helper, instant, 5 y circle on its target
        public const uint MegaflareTower = 9951;    // 0x26DF, helper, 8.0s cast, 3 y circle at a spot
        public const uint MegaflareStrike = 9952;   // 0x26E0, helper, instant, 80 y round it
        public const uint MegaflareDive = 9953;     // 0x26E1, Bahamut Prime, 4.0s cast, 60 y by 12 y line
        public const uint QuickmarchTrio = 9954;    // 0x26E2 to 0x26E7, Bahamut Prime, 4.0s cast, no area of its own
        public const uint BlackfireTrio = 9955;
        public const uint FellruinTrio = 9956;
        public const uint HeavensfallTrio = 9957;
        public const uint TenstrikeTrio = 9958;
        public const uint GrandOctet = 9959;
        public const uint BahamutPrimesFavor = 9960; // 0x26E8, Bahamut Prime's helper, instant, on Twintania and Nael
        public const uint Exaflare = 9967;       // 0x26EF, boss-body cast, no AOE of its own
        public const uint ExaflareFirst = 9968;  // 0x26F0, helper, 4.0s cast, arrow omen, 6y circle
        public const uint ExaflareRest = 9969;   // 0x26F1, helper, instant, 6y circle
        public const uint AkhMorn = 9962;        // 0x26EA, boss-body, 4.0s cast, 4y circle on his target
        public const uint AkhMornRest = 9963;    // 0x26EB, boss-body, instant, the same
        public const uint MornAfah = 9964;       // 0x26EC, boss-body, 6.0s cast, 4y circle on its target
        public const uint MornAfahEnrage = 9965; // 0x26ED, boss-body, 10.0s cast, 4y circle on its target
        public const uint MornAfahEnrageRest = 9966; // 0x26EE, boss-body, instant, the same
    }
}
