namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

// Fatebreaker's ids, kept out of upstream's FruConstants. Its nested classes are P1-prefixed so a file can take both
// statically.
public static class FruP1Constants
{
    // Fair Skies, the only weather in the zone's weather table: the arena as it shows on entering the duty, before the
    // Usurper's Irradiance replaces it.
    public const byte P1Weather = 2;
    // UNVERIFIED: BGM_EX5_Ban_13, the row before the Usurper's, taken as Fatebreaker's.
    public const ushort P1Bgm = 20134;
    // The arena in thick fog, while Utopian Sky's images are Concealed: the fight's white-out, the zone's weather that
    // draws the P1 arena fogged. UNVERIFIED: that the fight turns to this weather for it.
    public const byte UtopianSkyFog = 4;

    // InstanceContentTextData 41800 + index, sent through the duty director as the other phases' lines are.
    // Said as he walks in, with Utopian Sky's bar and as he falls.
    public static class P1BattleTalk
    {
        public const uint Director = 0x80000027;
        public const uint OnlyOneFitToProtectHer = 0x0;
        public const uint ShowMeYourStrength = 0x1;
        public const uint OnlyICanProtectHer = 0x2;
        public const uint Shows = 0x2;
    }

    public static class P1BNpcBaseId
    {
        public const uint Fatebreaker = 17819;
        public const uint FatebreakersImage = 17820;
        public const uint HaloOfFlame = 17821;
        public const uint HaloOfLevin = 17822;
    }

    public static class P1BNpcNameId
    {
        public const uint Fatebreaker = 9707;
        public const uint FatebreakersImage = 9708;
        public const uint HaloOfFlame = 9710;
        public const uint HaloOfLevin = 9711;
    }

    public static class P1ActionId
    {
        public const uint AutoAttack = 40116;
        public const uint BurntStrikeFireCentre = 40129;
        public const uint BlastburnCentre = 40130;
        public const uint TowerSingleFire = 40131;
        public const uint UnmitigatedExplosionFire = 40132;
        public const uint BurntStrikeLightningCentre = 40133;
        public const uint BurnoutCentre = 40134;
        public const uint TowerSingleLightning = 40135;
        public const uint UnmitigatedExplosionLightning = 40136;
        public const uint TowerTwoFire = 40122;
        public const uint TowerThreeFire = 40123;
        public const uint TowerFourFire = 40124;
        public const uint TowerTwoLightning = 40125;
        public const uint TowerThreeLightning = 40126;
        public const uint TowerFourLightning = 40127;
        public const uint FallOfFaithFire = 40137;
        public const uint SolemnChargeFire = 40138;
        public const uint FallOfFaithLightning = 40140;
        public const uint SolemnChargeLightning = 40141;
        public const uint SinsmiteFallOfFaith = 40142;
        public const uint BowShock = 40143;
        public const uint CyclonicBreakFire = 40144;
        public const uint CyclonicBreakProtean = 40145;
        public const uint CyclonicBreakFollowUp = 40146;
        public const uint SinsmokePairs = 40147;
        public const uint CyclonicBreakLightning = 40148;
        public const uint SinsmiteSpread = 40149;
        public const uint TurnOfTheHeavensFire = 40150;
        public const uint TurnOfTheHeavensLightning = 40151;
        public const uint BrightfireSmall = 40152;
        public const uint BrightfireLarge = 40153;
        public const uint UtopianSkyFire = 40154;
        public const uint UtopianSkyLightning = 40155;
        public const uint Sinblaze = 40156;
        public const uint BlastingZone = 40157;
        public const uint BlastingZoneBar = 40158;
        public const uint SinboundFireIII = 40159;
        public const uint SinboundThunderIII = 40160;
        public const uint BurntStrikeFire = 40161;
        public const uint Blastburn = 40162;
        public const uint BurntStrikeLightning = 40163;
        public const uint Burnout = 40164;
        public const uint BoundOfFaith = 40165;
        public const uint SolemnChargeBoundOfFaith = 40166;
        public const uint SinsmokeBoundOfFaith = 40167;
        public const uint PowderMarkTrail = 40168;
        public const uint BurnMark = 40169;
        public const uint BurnishedGlory = 40170;
        public const uint FloatingFetters = 40171;
        // Unnamed; a hidden helper's hit on Fatebreaker's own Fall of Faith prey, just before his fetters.
        public const uint FettersHit = 40172;
        // Unnamed; Fatebreaker's snap back to the middle before his towers.
        public const uint Reposition = 40173;
        public const uint ImageCyclonicBreakFire = 40329;
        public const uint ImageCyclonicBreakLightning = 40330;
    }

    public static class P1StatusId
    {
        public const ushort FloatingFetters = 2304;
        // How high it lifts its holder. UNVERIFIED: that this is what its param is.
        public const ushort FloatingFettersLift = 200;
        public const ushort PowderMarkTrail = 4166;
        // Burnished Glory's, not the Bleeding (3078) of later phases.
        public const ushort BurnishedGloryBleed = 2951;
        // On Utopian Sky's images from a few seconds after they appear until just before their Blasting Zone.
        public const ushort Concealed = 1621;
        // On each Bound of Faith prey from just after its tether, Prey until the stack lands.
        public const ushort Prey = 1051;
        public const ushort FatedBurnMark = 4165;
        public const float FatedBurnMarkLasts = 15f;
    }

    public static class P1TetherId
    {
        // chn_tergetfix2k1 and chn_tergetfix_ble1v.
        public const ushort Fire = 249;
        public const ushort Lightning = 287;
    }

    public static class P1LockonId
    {
        public const uint PowderMarkTrail = 218;   // tank_lockon02k1
    }

    // The images raise their swords through their model state. UNVERIFIED: when, in the fight.
    public const byte SwordRaised = 4;
}
