using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Nidhogg and Hraesvelgr's own ids and measures; what upstream's Wroth Flames drill also uses is in DsrConstants.
public static class DsrP6Constants
{
    public static class P6ActionId
    {
        public const uint NidhoggSwing = 0x6D2A;
        public const uint HraesvelgrSwing = 0x6D22;

        // Dread is Nidhogg's, Great is Hraesvelgr's; the glowing one's own mouth lights up on its bar.
        public const uint DreadWyrmsbreath = 0x6D32;
        public const uint DreadWyrmsbreathGlowing = 0x6D33;
        public const uint GreatWyrmsbreath = 0x6D34;
        public const uint GreatWyrmsbreathGlowing = 0x6D35;
        public const uint FlameBreath = 0x6D36;
        public const uint IceBreath = 0x6D37;
        public const uint SwirlingBlizzard = 0x6D38;
        public const uint DarkOrb = 0x6D39;
        public const uint HolyOrb = 0x6D3A;
        public const uint DarkBreath = 0x6D3B;
        public const uint HolyBreath = 0x6D3C;
        public const uint StaggeringBreath = 0x6D3D;

        public const uint MortalVow = 0x6D30;

        public const uint HraesvelgrAkhAfah = 0x6D41;
        public const uint HraesvelgrAkhAfahHit = 0x6D42;
        public const uint NidhoggAkhAfah = 0x6D43;
        public const uint NidhoggAkhAfahHit = 0x6D44;

        // The wing is the half he strikes: his left the south, his right the north. His head is down for the plumes on
        // the two nearest him and up for the two farthest.
        public const uint LeftWingHeadDown = 0x6D23;
        public const uint LeftWingHeadUp = 0x6D24;
        public const uint LeftWingHit = 0x6D25;
        public const uint RightWingHeadDown = 0x6D26;
        public const uint RightWingHeadUp = 0x6D27;
        public const uint RightWingHit = 0x6D28;
        public const uint HallowedPlume = 0x6D29;

        public const uint NidhoggCauterize = 0x6D3E;
        public const uint Touchdown = 0x6D40;
        public const uint TouchdownHit = 0x70E7;
        public const uint RevengeOfTheHorde = 0x6D21;
    }

    public static class P6StatusId
    {
        public const ushort SolemnVow = 2895;
        public const ushort Neurolink = 2834;
        // Nameless; Hraesvelgr carries it all phase.
        public const ushort HraesvelgrsForm = 2812;
        public const ushort HraesvelgrsFormParam = 2550;

        public const ushort Boiling = 2898;
        public const ushort Freezing = 2899;
        public const ushort Pyretic = 960;
        public const ushort DeepFreeze = 3480;
        public const ushort IceResistanceDownII = 2903;
        public const ushort Frostbite = 2946;

        public const ushort CaughtByAPlume = SimOnlyStatus.First + 0x20;

        // Last Bastion, Land Waker, Dark Force and Gunmetal Soul.
        public static readonly ushort[] TankLimitBreak3s = [196, 863, 864, 1931];
        // Stronghold too.
        public static readonly ushort[] TankLimitBreaks = [195, .. TankLimitBreak3s];
    }

    public static class P6TetherId
    {
        public const ushort Fire = 194;
        public const ushort Ice = 195;
        public const ushort TooShort = 196;
        public const ushort HitNidhogg = 1;
        public const ushort HitHraesvelgr = 2;
    }

    public static class P6BattleTalkId
    {
        public const uint MinstrelBeforeTheDragons = 32625;
        public const uint WrigglingMaggots = 32610;
        public const uint ISworeToShiva = 32611;
        public const uint IThankThee = 32612;
    }

    public static class P6Geometry
    {
        // The dragons' own places, west and east.
        public const float DragonsStand = 22f;
        // Where a dive starts: past the north or south wall.
        public const float DiveStarts = 34f;
        public const float LaneCentre = 11f;
        // From the dragon's middle: a shorter tether shows TooShort and its breath hits harder.
        public const float TetherLongerThan = 23f;
        // UNVERIFIED: that a breath kills from here in. It grows with every yalm the tether is short, past what a
        // non-tank who also takes the other element lives through.
        public const float TetherKillsUnder = 21f;
        // UNVERIFIED: how near a landing kills.
        public const float TouchdownKillsWithin = 10f;
        public const float HraesvelgrLandsAt = 25f;
    }

    // DirectorCheckpoint's step as the dragons come.
    public const uint TheDragonsStep = 0x2D;

    // The silent track: the fight stops P5's music as the dragons come and starts theirs as they show.
    public const ushort SilentBgm = 1;

    // The model state both show from Akh Afah's bar to its hits.
    public const byte AkhAfahModelState = 0x1C;

    // Of a tank's health, what has to be off each buster.
    public static class P6Mitigation
    {
        public const float Plume = 0.25f;
        public const float StaggeringBreath = 0.30f;
        public const float FrontOfADive = 0.56f;
    }
}
