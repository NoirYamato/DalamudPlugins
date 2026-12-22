using AnoMech.Core.Game.Ai;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P2Forsaken.Ai;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

public sealed class UmadP2ForsakenKefkaBuddiesAi : UmadP2ForsakenKefkaLpduAi
{
    public override string Name => "Buddies, G1/G2";
    public override IScenarioAi<UmadP2ForsakenState> Forsaken => new UmadP2ForsakenP3ZBuddyMeowAi();
}
