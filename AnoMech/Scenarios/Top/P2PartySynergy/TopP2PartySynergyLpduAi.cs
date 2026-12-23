using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public class TopP2PartySynergyLpduAi : IScenarioAi<TopP2PartySynergyState>
{
    public string Name => "[LPDU] BPOG/GOPB";
    public string? Group => "EU";

    private TopP2PartySynergyState state = null!;
    private List<PartyRole> symbolFlexers = [];

    public void Run(TopP2PartySynergyState s, SimWorld world)
    {
        state = s;
        symbolFlexers = SymbolFlexers();
        var ai = new AiManager(world);
        ai.Move(1f, LightPartyColumns);
        ai.Move(8.5f, SymbolFlexersCrossingOver, sprint: true);
        ai.Move(8.5f, TheRestKeepingTheirColumnSpots);
        ai.Move(11f, AttackDodge, arrivalTime: 14.8f);
        ai.Move(16f, SpreadPositions, arrivalTime: 21.5f);
        ai.Move(23f, KnockbackPositions, arrivalTime: 28.4f);
        ai.Move(30f, StackPositions, arrivalTime: 33f);
    }

    private ISwapStep LightPartyColumns()
    {
        return AiMove.Create(
            new(-8, -6),
            new(8, -6),
            new(-8, -3),
            new(8, -3),
            new(-8, 0),
            new(8, 0),
            new(-8, 3),
            new(8, 3)
        ).NaturalOrder();
    }

    private IAiMove LightPartyColumnsAfterSymbolFlex()
    {
        return LightPartyColumns().ApplySwaps(TradeColumnSpotsBetweenSymbolFlexers);
    }

    private IAiMove SymbolFlexersCrossingOver() => OnlyFor(symbolFlexers.Contains, LightPartyColumnsAfterSymbolFlex());

    private IAiMove TheRestKeepingTheirColumnSpots() => OnlyFor(r => !symbolFlexers.Contains(r), LightPartyColumnsAfterSymbolFlex());

    private static IAiMove OnlyFor(Func<PartyRole, bool> who, IAiMove move) =>
        AiMove.Create(Enumerable.Range(0, 8).Select(i => who((PartyRole)i) ? move[i] : null).ToArray()).NaturalOrder();

    private IAiMove AttackDodge()
    {
        return AiMove.Create(
                         new(-1, 1),
                         new(1, 1),
                         new(-1, 1),
                         new(1, 1),
                         new(-1, 1),
                         new(1, 1),
                         new(-1, 1),
                         new(1, 1)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SwapIntoLightPartySides)
                     .ApplyPositions(ScaleToAttackSafeSpot, KeepLightPartyOneInWesternPocket, state.AttackDir.Apply);
    }

    private static readonly Vector2?[] MidGlitchSpreadSpots =
    [
        new(-11.13f, -15.89f),
        new(11.13f, -15.89f),
        new(-11.63f, -4.82f),
        new(11.63f, -4.82f),
        new(-11.63f, 4.82f),
        new(11.63f, 4.82f),
        new(-11.13f, 15.89f),
        new(11.13f, 15.89f),
    ];

    private static readonly Vector2?[] RemoteGlitchSpreadSpotsOnTheShurikens =
    [
        new(-13.72f, -13.72f),
        new(13.72f, -13.72f),
        new(-18.74f, -5.02f),
        new(18.74f, -5.02f),
        new(-18.74f, 5.02f),
        new(18.74f, 5.02f),
        new(-13.72f, 13.72f),
        new(13.72f, 13.72f),
    ];

    private IAiMove SpreadPositions()
    {
        return AiMove.Create(state.Glitch == GlitchType.Far ? RemoteGlitchSpreadSpotsOnTheShurikens : MidGlitchSpreadSpots)
                     .Assignments(state.Order.List)
                     .ApplySwaps(SwapIntoLightPartySides, ReverseRightColumnOnFarGlitch)
                     .ApplyPositions(state.NewNorthA.Apply);
    }

    private IAiMove KnockbackPositions()
    {
        return AiMove.Create(
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SwapIntoLightPartySides, ReverseRightColumnOnFarGlitch, SwapSouthernmostStackWithPartner)
                     .ApplyPositions(SendRightGroupBehindOnMidGlitch, StretchToWallOnFarGlitch, state.NewNorthB.Apply);
    }

    private IAiMove StackPositions()
    {
        return AiMove.Create(
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SwapIntoLightPartySides, ReverseRightColumnOnFarGlitch, SwapSouthernmostStackWithPartner)
                     .ApplyPositions(SendRightGroupBehindOnMidGlitch, StretchToWallOnFarGlitch, StepOutOnMidGlitch, state.NewNorthB.Apply);
    }

    private void TradeColumnSpotsBetweenSymbolFlexers(IAiRoles s)
    {
        var leavingLightPartyOne = symbolFlexers.Where(IsLightPartyOne).OrderBy(LineupRank).ToList();
        var leavingLightPartyTwo = symbolFlexers.Where(r => !IsLightPartyOne(r)).OrderBy(LineupRank).ToList();
        for (var i = 0; i < leavingLightPartyOne.Count; i++)
            s.ByRole(leavingLightPartyOne[i], leavingLightPartyTwo[i]);
    }

    private void SwapIntoLightPartySides(IAiRoles s)
    {
        for (var i = 0; i < 4; i++)
            if (!EndsInLightPartyOne(s.RoleAt(2 * i)))
                s.ByPosition(2 * i, 2 * i + 1);
    }

    private void ReverseRightColumnOnFarGlitch(IAiRoles s)
    {
        if (state.Glitch != GlitchType.Far) return;
        s.ByPosition(1, 7);
        s.ByPosition(3, 5);
    }

    private void SwapSouthernmostStackWithPartner(IAiRoles s)
    {
        var first = s.PositionOf(state.Stacks[0]);
        var second = s.PositionOf(state.Stacks[1]);
        if (first % 2 != second % 2) return;
        var southernmost = s.RoleAt(Math.Max(first, second));
        s.ByRole(southernmost, TetherPartner(southernmost));
    }

    private void ScaleToAttackSafeSpot(IAiPositions move)
    {
        if (state.AttackF == OmegaAttack.Legs)
        {
            move.Multiply(1.77f);
            if (state.AttackM == OmegaAttack.Sword)
                move.MultiplyY(-1f);
        }
        else if (state.AttackM == OmegaAttack.Sword)
        {
            move.MultiplyY(0f);
            move.Multiply(11f);
        }
        else
            move.Multiply(7.07f);
    }

    private void KeepLightPartyOneInWesternPocket(IAiPositions move)
    {
        if (MathF.Cos(state.AttackDir.RadiansFromNorth) < 0)
            move.MultiplyX(-1f);
    }

    private void SendRightGroupBehindOnMidGlitch(IAiPositions move)
    {
        if (state.Glitch != GlitchType.Mid) return;
        for (var i = 0; i < 4; i++)
            move.Rotate(2 * i + 1, MathF.PI / 2);
    }

    private void StretchToWallOnFarGlitch(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Far)
            move.Multiply(19f / 15);
    }

    private void StepOutOnMidGlitch(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Mid)
            move.Multiply(16.2f / 15);
    }

    private List<PartyRole> SymbolFlexers()
    {
        var flexers = new List<PartyRole>();
        for (var i = 0; i < 4; i++)
        {
            var a = state.Order[2 * i];
            var b = state.Order[2 * i + 1];
            if (IsLightPartyOne(a) == IsLightPartyOne(b))
                flexers.Add(LineupRank(a) > LineupRank(b) ? a : b);
        }
        return flexers;
    }

    private bool EndsInLightPartyOne(PartyRole role) => IsLightPartyOne(role) != symbolFlexers.Contains(role);

    private PartyRole TetherPartner(PartyRole role) => state.Order[Array.IndexOf(state.Order.List, role) ^ 1];

    private static bool IsLightPartyOne(PartyRole role) =>
        role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static int LineupRank(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.RegenHealer or PartyRole.ShieldHealer => 1,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 2,
        _ => 3,
    };
}
