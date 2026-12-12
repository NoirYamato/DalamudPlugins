using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float FellruinGathers = 6.5f;
    private const float ReadsTheQuote = 8.9f;
    private const float AfterTheFirstMove = 13.51f;
    private const float AfterTheSecondMove = 16.6f;
    private const float SpreadsForTheMeteors = 20.6f;
    private const float BackToTheMiddle = 24.0f;
    private const float RavenDiveOut = 11f;
    private const float TanksRavenDiveOut = 6f;
    private const float FetchesAheadOfNaelsParty = 1.5f;
    private const float MeteorRing = 6f;
    private const float HoldsHimOutside = 3.5f;
    private static readonly Vector2 BehindNael = new(0f, 2.5f);
    private static readonly Vector2 MainTankAtTheDynamo = new(-1.2f, -3.5f);
    private static readonly Vector2 OffTankAtTheDynamo = new(1.2f, -3.5f);

    private static readonly IReadOnlyDictionary<UcobSpot, (float RavenDive, float Meteors)> FellruinBearings =
        new Dictionary<UcobSpot, (float, float)>
        {
            [UcobSpot.L2] = (283f, 330f), [UcobSpot.L3] = (260f, 270f), [UcobSpot.L4] = (238f, 210f),
            [UcobSpot.R2] = (77f, 30f), [UcobSpot.R3] = (100f, 90f), [UcobSpot.R4] = (122f, 150f),
        };

    private Vector2 Fellruin(PartyRole seat, float now)
    {
        if (now < F + ReadsTheQuote) return Middle;
        var moves = FellruinMoves(state.FellruinQuote);
        var tank = UcobP3BahamutPrimeState.Tanks.Contains(seat);
        if (now < F + AfterTheFirstMove) return AroundNael(seat, moves[0]);
        if (now < F + AfterTheSecondMove)
        {
            if (!tank) return AroundNael(seat, moves[1]);
            return Fetch(seat, FetchesAheadOfNaelsParty, NaelFrame)
                ?? (moves[1] == UcobQuoteMove.Dynamo ? AroundNael(seat, moves[1]) : LinkCentre(SideLink(seat)));
        }
        if (now < F + SpreadsForTheMeteors)
            return tank ? Fetch(seat, FetchesAheadOfNaelsParty, NaelFrame) ?? LinkCentre(SideLink(seat)) : LinkCentre(LinkOf(UcobP3Boss.Nael));
        if (now < F + BackToTheMiddle)
        {
            if (!tank) return InsideTheWall(LinkFrame(LinkOf(UcobP3Boss.Nael)).At(FellruinBearings[UcobSeats.SpotOf(seat)].Meteors, MeteorRing));
            return seat == PartyRole.MainTank ? OutsideHim : LinkCentre(LinkOf(UcobP3Boss.Twintania));
        }
        return seat == Holder(PartyRole.MainTank) ? OutsideHim : Middle;
    }

    private Frame NaelFrame => new(Nael, BearingFrom(Nael, Middle));

    private Vector2 AroundNael(PartyRole seat, UcobQuoteMove move)
    {
        var frame = NaelFrame;
        if (move == UcobQuoteMove.Dynamo)
            return frame.At(seat switch
            {
                PartyRole.MainTank => MainTankAtTheDynamo,
                PartyRole.OffTank => OffTankAtTheDynamo,
                _ => BehindNael,
            });
        return InsideTheWall(seat switch
        {
            PartyRole.MainTank => frame.At(330f, TanksRavenDiveOut),
            PartyRole.OffTank => frame.At(30f, TanksRavenDiveOut),
            _ => frame.At(FellruinBearings[UcobSeats.SpotOf(seat)].RavenDive, RavenDiveOut),
        });
    }

    private Vector2 OutsideHim => Bahamut.Length() < 0.01f ? HoldsHimFrom : Bahamut + Vector2.Normalize(Bahamut) * HoldsHimOutside;

    private WaymarkSlot LinkOf(UcobP3Boss boss) => state.FellruinLinkOf(boss);

    private WaymarkSlot SideLink(PartyRole seat)
    {
        var naels = LinkBearings[LinkOf(UcobP3Boss.Nael)];
        var side = (naels + (seat == PartyRole.MainTank ? 120f : 240f)) % 360f;
        return LinkBearings.First(link => System.MathF.Abs(link.Value - side) < 1f).Key;
    }

    private static Vector2 LinkCentre(WaymarkSlot link) => Flat(LinkSpot(link));

    private static Frame LinkFrame(WaymarkSlot link) => new(LinkCentre(link), BearingFrom(LinkCentre(link), Middle));
}
