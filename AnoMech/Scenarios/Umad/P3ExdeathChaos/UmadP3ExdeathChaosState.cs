using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP3Constants;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

// One pair of Thunder III hits: who takes which, and whether one tank takes both under its invulnerability.
public sealed record UmadP3Thunder(PartyRole First, PartyRole Second)
{
    public bool Invulnerable => First == Second;
}

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it.
public sealed class UmadP3ExdeathChaosState
{
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Rolled at the start, though each plays much later: Limit Cut's holds the winds and the wind crystal's corner, which
    // Bowels of Agony gives out.
    public UmadP3LimitCutState LimitCut { get; }
    public UmadP3BlackHoleState BlackHole { get; }

    // Who has which boss until the second Decisive Battle, when they trade.
    public PartyRole ExdeathTank { get; }
    public PartyRole ChaosTank => ExdeathTank == MainTank ? OffTank : MainTank;

    // The wind crystal's corner, which the party takes as north.
    public Direction WindNorth { get; }
    public bool FireOnTheRight { get; }
    public Vector2 WindCrystal => OnTheRing(WindNorth);
    public Vector2 FireCrystal => OnTheRing(WindNorth.Rotate(FireOnTheRight ? 2 : -2));
    public Vector2 WaterCrystal => OnTheRing(WindNorth.Rotate(FireOnTheRight ? -2 : 2));

    // The element that runs out first, and a support and a damage dealer for each.
    public UmadP3Element FirstElement { get; }
    public IReadOnlyList<PartyRole> FireHolders { get; }
    public IReadOnlyList<PartyRole> WaterHolders { get; }

    // The cast of the first Implosion; Black Hole rolls its own.
    public uint Implosion { get; }

    // The five pairs of hits, in the fight's order.
    public IReadOnlyList<UmadP3Thunder> Thunders { get; }

    // Where the run starts (Start from), and when that is on the phase's clock.
    public UmadP3ExdeathChaosPart StartsWith { get; }
    public float StartsAt => UmadP3ExdeathChaosParts.FightClock(StartsWith);

    internal SimEnemy? Kefka { get; set; }
    internal SimEnemy? Chaos { get; set; }
    internal SimEnemy? Exdeath { get; set; }

    public UmadP3ExdeathChaosState(SimWorld world, UmadP3ExdeathChaosStateOverrides overrides)
    {
        var rng = world.Rng;
        LimitCut = new UmadP3LimitCutState(rng.Fork("umad-p3-limit-cut"), world.Party, overrides.LimitCut());
        BlackHole = new UmadP3BlackHoleState(world, overrides.BlackHole(), rng.Fork("umad-p3-black-hole"));

        ExdeathTank = overrides.ExdeathTank switch
        {
            UmadP3Tank.MainTank => MainTank,
            UmadP3Tank.OffTank => OffTank,
            _ => world.Party.PlayerRole == MainTank && IsPaladin(world.Party, MainTank) ? OffTank : MainTank,
        };

        WindNorth = new Direction(MathF.PI - UmadP3LimitCutState.SpotHeading(LimitCut.BossSpot));
        var fire = rng.Fork("umad-p3-fire").NextBool();
        FireOnTheRight = overrides.FireOnTheRight ?? fire;

        var first = rng.Fork("umad-p3-first-element").NextBool() ? UmadP3Element.Fire : UmadP3Element.Water;
        FirstElement = overrides.FirstElement ?? first;

        var elements = rng.Fork("umad-p3-elements");
        var supports = elements.Shuffle(Supports).Take(2).ToArray();
        var dps = elements.Shuffle(Dps).Take(2).ToArray();
        var own = world.Party.PlayerRole;
        if (overrides.OwnElement is { } picked) Seat(own.IsDps() ? dps : supports, own.IsDps() ? Dps : Supports, own, picked);
        FireHolders = overrides.FireHolders is { } fires ? [fires.Support, fires.Dps] : [supports[0], dps[0]];
        WaterHolders = overrides.WaterHolders is { } waters ? [waters.Support, waters.Dps] : [supports[1], dps[1]];

        var implosion = rng.Fork("umad-p3-implosion").NextBool() ? UmadP3Implosion.FrontAndBack : UmadP3Implosion.Sides;
        Implosion = (overrides.Implosion ?? implosion) == UmadP3Implosion.FrontAndBack
            ? ActionId.LongitudinalImplosion : ActionId.LatitudinalImplosion;

        Thunders =
        [
            new(ExdeathTank, ChaosTank),
            Planned(overrides.LimitCutThunder) ?? new(ExdeathTank, ExdeathTank),
            new(ChaosTank, ExdeathTank),
            Planned(overrides.FirstBlackHoleThunder) ?? new(ChaosTank, ChaosTank),
            Planned(overrides.SecondBlackHoleThunder) ?? new(ChaosTank, ExdeathTank),
        ];

        StartsWith = StartFromSetting.Of(overrides.StartFrom, UmadP3ExdeathChaosParts.All);
    }

    // How long the first and the second element last.
    public float LastsFor(UmadP3Element element) => element == FirstElement ? P3Duration.ShortElement : P3Duration.LongElement;

    private static Vector2 OnTheRing(Direction corner)
    {
        var at = corner.Apply(new Vector3(0f, 0f, -P3Geometry.CrystalRing));
        return new Vector2(at.X, at.Z);
    }

    private static UmadP3Thunder? Planned(ThunderIIIAssignment? plan)
    {
        if (plan is not { } picked) return null;
        var (first, second) = ThunderIIIPlanning.Roles(picked);
        return new(first, second ?? first);
    }

    // `holders` has the fire holder, then the water one.
    private static void Seat(PartyRole[] holders, PartyRole[] group, PartyRole own, UmadP3OwnElement picked)
    {
        var wants = picked switch { UmadP3OwnElement.Fire => 0, UmadP3OwnElement.Water => 1, _ => -1 };
        var has = Array.IndexOf(holders, own);
        if (has == wants) return;
        if (wants < 0) holders[has] = group.First(seat => !holders.Contains(seat));
        else if (has < 0) holders[wants] = own;
        else (holders[0], holders[1]) = (holders[1], holders[0]);
    }

    private static bool IsPaladin(SimParty party, PartyRole seat)
        => party.Get(seat) is ISimPartyMember member && (JobId)member.ClassJob == JobId.Paladin;
}
