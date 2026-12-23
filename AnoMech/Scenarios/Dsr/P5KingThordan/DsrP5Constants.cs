using System.Numerics;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// What the whole of P5 needs beside the two Heavens' own rows, which are in DsrConstants.
public static class DsrP5Constants
{
    public static class P5BNpcBaseId
    {
        // The two dragons at his side as he arrives; Vedrfolnir beside them stays for the whole phase.
        public const uint OpeningDarkscale = 12647;
        public const uint OpeningVidofnir = 12648;
    }

    public static class P5ActionId
    {
        public const uint Yields = 0x6667;
        public const uint Incarnation = 0x6B86;
        public const uint TheDragonsEye = 0x6B87;
        public const uint AethericBurst = 0x6B88;
        public const uint MeteorImpact = 0x6B98;
    }

    public static class P5TetherId
    {
        public const ushort TheDragonsServe = 165;
    }

    public static class P5Geometry
    {
        public const float MeteorCircles = 14f;
        // Where Liquid Heaven's five usually drop, as Vedrfolnir north, for a run starting after them.
        public static readonly Vector2[] LiquidHeavens = [new(13f, 1.5f), new(13f, 1.5f), new(15f, 1f), new(15f, 1f), new(12f, 1f)];
        // Where Altar Flare's last circle lies, likewise.
        public static readonly Vector2 LastAltarFlare = new(-8.5f, -0.2f);
        // Where Wings of Salvation's circles lie, as Guerrique north, for a run starting after they were cast.
        public static readonly Vector2[] Wings = [new(-20.1f, 0f), new(-12.5f, 15.6f), new(12.5f, 15.6f), new(20.1f, 0f)];
    }

    // Limit break units, 10,000 to the bar.
    public static class P5Gauge
    {
        public const float UnitsPerBar = 10000f;
        public const float AsHeArrives = 2200f;
        public const float EveryTick = 220f;
        public const float TickSeconds = 3f;
        public const float WrathSurvived = 2500f;
        public const float HeavyHit = 300f;
        public const float Heavensflame = 1875f;
    }

    // King Thordan's model state as he yields.
    public const byte Kneels = 6;

    // NpcYell rows, printed in chat.
    public static class P5Yell
    {
        public const uint MyReignBegins = 13599;
        public const uint WhatIsThyBidding = 13600;
        public const uint InTheNameOfKingThordan = 13601;
        public const uint GloryBeToTheFury = 13602;
        public const uint ToMe = 13581;
        public const uint ThePowerIsMine = 13582;
        public const uint TheGloryIsMine = 13583;
        public const uint IYield = 13586;
        public const uint YourCompassion = 13588;
        public const uint NoneShallEscape = 3786;
        public const uint YouAreMine = 3785;
        public const uint BloodAndSteel = 3803;
        public const uint YouDefy = 3788;
        public const uint BegonePests = 3787;
    }

    public static class P5Line
    {
        public const uint HowDoYouPropose = 32627;
        public const uint YouAreAFool = 32628;
        public const uint LastsMs = 5000;
    }
}
