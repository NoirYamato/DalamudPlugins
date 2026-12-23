using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

// The rewind's own ids and times, on the clock that starts as P4's eyes fall. The knights are DsrKnights', the prison
// DsrPlanarPrison's, Charibert's cuts DsrBrightwings', Haurchefant under the spear DsrHaurchefant's.
public static class DsrRewindConstants
{
    public static class RewindActionId
    {
        public const uint Pierce = 0x695B;
        // Haurchefant's own, as the spear breaks.
        public const uint HaurchefantIsFreed = 0x6317;
    }

    public static class RewindYell
    {
        public const uint YouAreUnharmed = 13580;
    }

    public const byte HaurchefantStandsFree = 0x1C;
    public const ushort NoBgm = 1;

    public static class At
    {
        public const float Music = 17.10f;
        public const float PlanarPrison = 17.64f;
        // On Haurchefant, whom it leaves below half his health.
        public const float PureOfHeartLands = 54.46f;
        public const float HaurchefantFalters = 54.6f;
        public const float SpearTargetable = 55.65f;
        public const float CharibertLeaves = PlanarPrison + DsrPlanarPrison.CharibertLeavesAt;
        public const float Pierce = 58.33f;
        // The spear falls at a set time, since the sim holds no health. Pierce would land at 69.3.
        public const float SpearBreaks = 67.0f;
    }

    // From a tank's press to its limit break 3 on Haurchefant, who has to be there for it to reach, and the latest that
    // saves him. UNVERIFIED: whether one before he runs in finds him, and one a moment later still counts.
    public const float LimitBreakReachesHimAfter = 1.2f;
    public const float LimitBreakFindsHimFrom = At.PlanarPrison + DsrHaurchefant.RunsInAt;
    public const float LimitBreakOnHimBy = 27.94f;
    // A spent gauge fills this slowly from the party alone: 110 of its 30,000 every 3 s.
    public const float GaugeFillsIn = 818f;

    // Haurchefant's health as good healers keep it, in shares of the whole: the shockwaves take little while the
    // limit break lasts and five times as much after it, and Pure of Heart takes most of what the healers put back.
    public static readonly IReadOnlyList<(float At, float Share)> HaurchefantsHealth =
    [
        (29.4f, 1f), (33.7f, 0.95f), (36f, 0.925f), (38f, 0.81f), (40f, 0.74f), (44f, 0.69f), (46f, 0.75f), (48f, 0.83f), (50f, 0.86f),
        (52f, 0.905f), (54.45f, 0.935f), (54.46f, 0.39f), (56f, 0.43f), (58f, 0.45f), (66f, 0.49f), (71f, 0.62f),
    ];
}
