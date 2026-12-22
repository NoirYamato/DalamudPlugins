using System;
using System.Numerics;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P1's ids and shapes beyond UmadConstants, which holds what Tele-trouncing uses.
public static class UmadP1Constants
{
    public static class P1ActionId
    {
        public const uint DoubleTroubleTrap = 0xBAA6; // the bar; UmadConstants has the stack it leaves
        public const uint WaveCannon = 0xBAA8;
        public const uint PulseWave = 0xBAA9;
        public const uint Explosion = 0xBAAA;
        public const uint UnmitigatedExplosion = 0xBAAB;
        public const uint Gravitas = 0xBAAC;
        public const uint GravitationalExplosionEarly = 0xBAAD;
        public const uint GravitationalExplosionLate = 0xBAAE;
        public const uint GravityIII = 0xBAAF;
        public const uint Vitrophyre = 0xBAB0;
        public const uint GravitationalWave = 0xBAB1;
        public const uint IntemperateWill = 0xBAB2;
        public const uint Hyperdrive = 0xC24B;
        public const uint RevoltingRuinIII = 0xC403;
        public const uint RevoltingRuinIIISecond = 0xC4E1;
        public const uint LightOfJudgment = 0xC622;
    }

    public static class P1EObjId
    {
        public const uint GravitasPuddle = 2015266;
        // Clear of the arrows' entity ids. UNVERIFIED, as is the Arg2 serial.
        public const uint GravitasPuddleEntityIdBase = 0x4000EBB0;
        public const uint GravitasPuddleArg2Serial = 0x4B;
    }

    public static class P1LockonId
    {
        public const uint TankBuster = 218;
    }

    // Kefka's lines, as indexes of the director's battle talk.
    public static class P1Line
    {
        public const uint FirstTime = 0;
        public const uint MakePeace = 1;
        public const uint OnlyJustBegun = 2;
        public const uint HookLineAndStinker = 10;
        public const uint DidNotWork = 11;
    }

    public static class P1Duration
    {
        public const float FirstTrap = 5f;
        public const float SecondTrap = 68f;
        public const float ThirdTrap = 49f;
        public const float WaveCannonVulnerability = 3.96f;
    }

    public static class P1Geometry
    {
        public const float RuinHalfAngle = MathF.PI / 3f;
        public const float PulseWaveThrow = 13f;
        // UNVERIFIED: the throw's speed, taken as Double-Trouble Trap's.
        public const float PulseWaveSpeed = 20f;
        public const float TowerRadius = 4f;
        public const float PuddleRadius = 5f;
        public const float MeteorRadius = 5f;

        // Where each statue's helpers stand, on its prop.
        public static readonly Vector3 PulseWaveStatue = new(0f, 18.5f, -44f);
        public static readonly Vector3 WaveCannonStatue = new(0f, 0f, -35f);
        public static readonly Vector3 GravitasStatue = new(2.5f, 22.5f, -73f);
        public static readonly Vector3 VitrophyreStatue = new(26f, 7f, -58.5f);
    }

    // How much of each tank hit the tank's own presses have to take, the party's usual mitigation and shields counted in.
    public static class P1Mitigation
    {
        public const float Ruin = 0.44f;
        public const float Hyperdrive = 0.2f;
    }
}
