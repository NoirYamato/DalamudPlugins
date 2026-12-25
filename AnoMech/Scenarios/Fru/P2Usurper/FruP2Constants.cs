namespace AnoMech.Scenarios.Fru.P2Usurper;

// The Usurper's phase's ids that upstream's FruConstants lacks. Its nested classes are P2-prefixed so a file can take
// both statically.
public static class FruP2Constants
{
    public static class P2BNpcBaseId
    {
        public const uint FrozenMirror = 17825;
        public const uint CrystalOfLight = 17827;
        public const uint CrystalOfDarkness = 17828;
        public const uint IceVeil = 17829;
        public const uint Gaia = 17830;
    }

    public static class P2BNpcNameId
    {
        public const uint FrozenMirror = 9317;
        public const uint IceVeil = 9358;
        public const uint CrystalOfLight = 13555;
        public const uint CrystalOfDarkness = 13556;
    }

    public static class P2ActionId
    {
        public const uint AutoAttack = 40176;
        public const uint MirrorMirror = 40179;
        public const uint QuadrupleSlap = 40191;
        public const uint QuadrupleSlapSecond = 40192;
        public const uint ReflectedScytheKick = 40204;
        public const uint ReflectedScytheKickCast = 40205;
        public const uint HallowedRayCast = 40210;
        public const uint HallowedRay = 40211;
        public const uint AbsoluteZeroCast = 40224;
        public const uint AbsoluteZero = 40333;
        public const uint SwellingFrost = 40225;
        public const uint HiemalStormCrystal = 40255;
        public const uint HiemalStorm = 40256;
        public const uint HiemalRay = 40257;
        public const uint SinboundBlizzardCast = 40258;
        public const uint SinboundBlizzard = 40262;
        public const uint EndlessIceAge = 40259;
        public const uint Icecrusher = 40121;
    }

    public static class P2StatusId
    {
        // Quadruple Slap's own, not the Physical Vulnerability Up (2940) of other phases.
        public const ushort SlapVulnerability = 4162;
        public const ushort DeepFreeze = 1150;
        public const ushort Invincibility = 775;
        // Unnamed and without an icon; the Usurper holds it while the ice veil covers her. Its param picks the effect it
        // plays on her (m0640_bousou_lp).
        public const ushort Encased = 2056;
        public const ushort EncasedParam = 171;
        // The ice veil's, once its invincibility is gone.
        public const ushort VulnerabilityDown = 2198;
    }

    public static class P2TimelineId
    {
        // mon_sp/m0640/mon_sp038, 20 s long: ice bursts out from her (1.2 s in), grows two wings (6.0) and breaks (13.9),
        // its last effect gone 16.0 s in. UNVERIFIED: that the game plays it on her directly; no action has it.
        public const ushort IceGrowsAndBreaks = 3238;
    }

    public static class P2TetherId
    {
        public const ushort GaiaToVeil = 112;
        public const ushort CrystalToVeil = 8;
        public const ushort HiemalRay = 84;
        public const ushort DarknessToGaia = 37;
    }

    public static class P2LockonId
    {
        public const uint QuadrupleSlap = 218;     // tank_lockon02k1
        public const uint HallowedRay = 525;
    }

    // The mirrors' MapEffect slots run 1 (north) to 8 clockwise; each lights blue or red, then goes.
    public static class P2MapEffect
    {
        public const byte FirstMirror = 1;
        public const uint BlueMirror = 0x00020001;
        public const uint RedMirror = 0x02000100;
        public const uint MirrorHide = 0x00080004;
        // The mountain of ice left in the middle once hers has broken.
        public const byte IntermissionIce = 24;
        public const uint IntermissionIceShow = 0x00020001;
        public const uint IntermissionIceHide = 0x00080004;
    }
}
