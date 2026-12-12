using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float QuickmarchReacts = 7.5f;
    private const float StepsOffTheTwisters = 13.25f;
    private const float GoesToTheShakers = 16.45f;
    private const float FetchesTheTethers = 18.9f;
    private const float BackBesideHim = 26.0f;
    private const float OutsideTheDives = 17f;
    private const float OffTheTwisters = 13.5f;
    private const float FetchesAhead = 2.5f;
    private const float HealerShakerOut = 20f;
    private static readonly Vector2 QuickmarchStack = new(0f, 7f);
    private static readonly Vector2 DpsShaker = new(0f, -15f);
    private static readonly IReadOnlyList<float> DiveRows = [-3.5f, -10.5f, 3.5f, 10.5f];

    private static readonly IReadOnlyDictionary<PartyRole, (float Bearing, float Out)> QuickmarchTethered =
        new Dictionary<PartyRole, (float, float)> { [PartyRole.MainTank] = (205f, 12f), [PartyRole.OffTank] = (155f, 12f) };

    private Frame QuickmarchFrame => new(Vector2.Zero, 45f * (int)state.QuickmarchSpot);

    private Vector2 Quickmarch(PartyRole seat, float now)
    {
        var frame = QuickmarchFrame;
        if (now < Q + StepsOffTheTwisters) return frame.At(DiveSpot(seat, OutsideTheDives));
        if (now < Q + GoesToTheShakers) return frame.At(DiveSpot(seat, OffTheTwisters));
        if (now >= Q + BackBesideHim) return BesideHim(seat);
        if (QuickmarchTethered.TryGetValue(seat, out var tethered))
            return (now >= Q + FetchesTheTethers ? Fetch(seat, FetchesAhead, frame) : null) ?? frame.At(tethered.Bearing, tethered.Out);
        if (state.QuickmarchMarked.Contains(seat)) return frame.At(QuickmarchStack);
        if (UcobP3BahamutPrimeState.Healers.Contains(seat))
            return frame.At(UcobSeats.SpotOf(seat).IsLeft() ? 272f : 88f, HealerShakerOut);
        return frame.At(DpsShaker);
    }

    private static Vector2 DiveSpot(PartyRole seat, float outside)
    {
        var spot = UcobSeats.SpotOf(seat);
        return new Vector2(spot.IsLeft() ? -outside : outside, DiveRows[spot.Number() - 1]);
    }
}
