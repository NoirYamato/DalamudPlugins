using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private static readonly Vector2 RightFoot = new(-3f, -5f);
    private static readonly Vector2 FirstWeightsDodge = new(4f, -4.6f);
    private static readonly Vector2 CrushStack = new(-2.6f, -4.4f);
    private static readonly Vector2 MainTankAtTheOrb = new(2.4f, -4.6f);
    private static readonly Vector2 OffTankAtTheOrb = new(2.8f, -3.7f);
    private static readonly Vector2 MeleeAtTheOrb = new(1.5f, -3.4f);
    private static readonly Vector2 OutOfTheThirdWeights = new(5.6f, -9.1f);
    private static readonly Vector2 SearingWindWest = new(-10.8f, -3.8f);
    private static readonly Vector2 OtherHealerWest = new(-11.3f, -4.6f);
    private static readonly Vector2 FreeMeleeNorthWest = new(-4.8f, -10.6f);
    private static readonly Vector2 CasterNorthWest = new(-6.3f, -11.6f);
    private static readonly Vector2 FirstMesohigh = new(-0.125f, 7.2f);
    private static readonly Vector2 RangedKnockedEast = new(5f, 5f);
    private static readonly Vector2 RangedRoundTheEast = new(11f, -6f);
    private static readonly Vector2 NorthWall = new(0f, -16.8f);
    private static readonly Vector2 SearingWindSouthWest = new(-5f, 9.4f);
    private static readonly Vector2 SearingWindSouthWall = new(-0.6f, 17.6f);
    private static readonly Vector2 DashDodge = new(-7.5f, -13.5f);
    private static readonly Vector2 MainTankDashDodge = new(-6.2f, -6.5f);
    private static readonly Vector2 SearingWindOffTheLine = new(-7.6f, 14.6f);
    private static readonly Vector2 SearingWindInTheEye = new(-6.7f, 8.5f);
    private static readonly Vector2 SecondMesohigh = new(-0.1f, 10.2f);
    private static readonly Vector2 SearingWindAfterTheMesohigh = new(-0.3f, 11.6f);
    private static readonly Vector2 WestOfUltima = new(-7f, -7.6f);
    private static readonly Vector2 MainTankWaitsForTheOrb = new(5.5f, -7.2f);
    private static readonly Vector2 MainTankAfterTheOrbs = new(5.2f, -8.9f);
    private static readonly Vector2 ActiveThreeParty = new(-5f, -8.5f);
    private static readonly Vector2 MainTankActiveThree = new(0f, -9.6f);
    private static readonly Vector2 OffTankHomingLasers = new(7f, -3f);
    private static readonly Vector2 SearingWindActiveThree = new(0f, 10.5f);

    private PartyRole OtherHealer => state.SearingWindHealer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

    private PartyRole FreeMelee => state.AnnihilationMelee == PartyRole.MeleeDpsA ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;

    private Vector2 IfritsSide(Vector2 v) => state.AnnihilationIfritSouthWest ? v : Mirrored(v);

    private IEnumerable<Beat> AnnihilationBeats(float s)
    {
        var c = s + 3f;
        return
        [
            new(c + 9.7f, () => Ring(RightFoot, Spread)),
            new(c + 11.95f, () => Ring(FirstWeightsDodge, Spread), Plans: true, Until: c + 14.9f),
            new(c + 14.95f, () => Ring(CrushStack, TightSpread), Plans: true, Until: c + 17.9f),
            new(c + 16.95f, () => Only(PartyRole.PhysRangedDps, FirstMesohigh), Plans: true, Until: c + 20.9f),
            new(c + 17.9f, OrbOnePoppers, Jitter: 0.1f),
            new(c + 17.9f, SpreadForTheSearingWind, Plans: true, Until: c + 20.9f),
            new(c + 19.45f, () => Only(OrbOnePopperSeats, seat => OutOfTheThirdWeights + SpreadOffset((int)seat, Spread)), Plans: true, Until: c + 20.9f),
            new(c + 21.2f, () => Only(PartyRole.PhysRangedDps, RangedKnockedEast), Plans: true, Until: c + 22.2f),
            new(c + 22.2f, AfterTheFirstFeatherRain, Plans: true, Until: c + 24.7f),
            new(c + 24.45f, OrbTwoPoppers, Jitter: 0.1f),
            new(c + 24.8f, AtTheWallsForTheDash, Plans: true, Until: c + 29.2f),
            new(c + 25.4f, () => Only([PartyRole.MainTank, PartyRole.OffTank], seat => NorthWall + SpreadOffset((int)seat, Spread)), Plans: true, Until: c + 29.2f),
            new(c + 29.25f, DodgeTheDash, Plans: true, Until: c + 32.05f),
            new(c + 31.35f, () => Only(PartyRole.MainTank, MainTankAtTheOrb), Plans: true, Until: c + 33.5f),
            new(c + 32.1f, IntoTheEye, Plans: true, Until: c + 34.8f),
            new(c + 34.0f, () => Only(PartyRole.MainTank, MainTankWaitsForTheOrb), Plans: true, Until: c + 37.8f),
            new(c + 34.85f, () => Only(state.SearingWindHealer, IfritsSide(SecondMesohigh)), Plans: true, Until: c + 37.4f),
            new(c + 37.0f, () => Only(PartyRole.MainTank, MainTankAtTheOrb), Jitter: 0.1f),
            new(c + 38.75f, () => Only(PartyRole.MainTank, MainTankAfterTheOrbs), Plans: true, Until: c + 42.1f),
            new(c + 39.65f, OutOfTheSecondFeatherRain, Plans: true, Until: c + 42.1f),
            new(c + 44.4f, ActiveThreeButTheSearingWind, Plans: true, Until: c + 51.9f),
            new(c + 45.0f, () => Only(state.SearingWindHealer, SearingWindActiveThree), Plans: true, Until: c + 51.9f),
            new(c + 52.0f, () => Only(state.SearingWindHealer, ActiveThreeParty + SpreadOffset((int)state.SearingWindHealer, Spread)), Plans: true, Until: c + 56f),
        ];
    }

    private PartyRole[] OrbOnePopperSeats => [PartyRole.MainTank, PartyRole.OffTank, state.AnnihilationMelee];

    private Vector2?[] OrbOnePoppers()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = MainTankAtTheOrb;
        spots[(int)PartyRole.OffTank] = OffTankAtTheOrb;
        spots[(int)state.AnnihilationMelee] = MeleeAtTheOrb;
        return spots;
    }

    private Vector2?[] OrbTwoPoppers()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = MainTankAtTheOrb;
        spots[(int)PartyRole.OffTank] = OffTankAtTheOrb;
        return spots;
    }

    private Vector2?[] SpreadForTheSearingWind()
    {
        var spots = new Vector2?[8];
        spots[(int)state.SearingWindHealer] = SearingWindWest;
        spots[(int)OtherHealer] = OtherHealerWest;
        spots[(int)FreeMelee] = FreeMeleeNorthWest;
        spots[(int)PartyRole.CasterDps] = CasterNorthWest;
        return spots;
    }

    private Vector2?[] AfterTheFirstFeatherRain()
    {
        var spots = Ring(NorthWall, Spread);
        spots[(int)PartyRole.MainTank] = MainTankAtTheOrb;
        spots[(int)PartyRole.OffTank] = OffTankAtTheOrb;
        spots[(int)PartyRole.PhysRangedDps] = RangedRoundTheEast;
        spots[(int)state.SearingWindHealer] = SearingWindSouthWest;
        return spots;
    }

    private Vector2?[] AtTheWallsForTheDash()
    {
        var spots = Ring(NorthWall, Spread);
        spots[(int)PartyRole.MainTank] = null;
        spots[(int)PartyRole.OffTank] = null;
        spots[(int)state.SearingWindHealer] = SearingWindSouthWall;
        return spots;
    }

    private Vector2?[] DodgeTheDash()
    {
        var spots = Ring(DashDodge, Spread);
        spots[(int)PartyRole.MainTank] = IfritsSide(MainTankDashDodge);
        spots[(int)state.SearingWindHealer] = IfritsSide(SearingWindOffTheLine);
        return spots;
    }

    private Vector2?[] IntoTheEye()
    {
        var spots = Ring(WestOfUltima, Spread);
        spots[(int)PartyRole.MainTank] = null;
        spots[(int)state.SearingWindHealer] = IfritsSide(SearingWindInTheEye);
        return spots;
    }

    private Vector2?[] OutOfTheSecondFeatherRain()
    {
        var spots = Ring(WestOfUltima, Spread);
        spots[(int)PartyRole.MainTank] = MainTankAfterTheOrbs;
        spots[(int)state.SearingWindHealer] = IfritsSide(SearingWindAfterTheMesohigh);
        return spots;
    }

    private Vector2?[] AfterAnnihilation()
    {
        var spots = ActiveThreeButTheSearingWind();
        spots[(int)state.SearingWindHealer] = ActiveThreeParty + SpreadOffset((int)state.SearingWindHealer, Spread);
        return spots;
    }

    private Vector2?[] ActiveThreeButTheSearingWind()
    {
        var spots = Ring(ActiveThreeParty, Spread);
        spots[(int)PartyRole.MainTank] = MainTankActiveThree;
        spots[(int)PartyRole.OffTank] = OffTankHomingLasers;
        spots[(int)state.SearingWindHealer] = null;
        return spots;
    }
}
