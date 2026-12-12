using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Blackfire: Nael on a rolled rim spot, Twintania 90 degrees clockwise of her and he opposite their midpoint, all three
// facing the middle. His dive marker on one player, whose spot his dive aims at as the marker shows; Liquid Hell five
// times on whoever stands farthest from Twintania; Thermionic Beam, which the whole party shares; four towers 45 degrees
// off Nael's bearing, any left empty bringing Megaflare Strike; Megaflare's markers on a tank, a healer and two DPS, its
// stack on one of them; four Hypernovas, each a puddle where its player stood; and he comes back to the middle.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float BlackfireDiveMarkerAt = B + 8.23f;
    public const float BlackfireLiquidHellsAt = B + 8.32f;
    public const float BlackfireDiveBarAt = B + 8.36f;
    public const float BlackfireBeamAt = B + 11.38f;
    public const float BlackfireTowerBarsAt = B + 14.36f;
    public const float BlackfireMarkersAt = B + 15.28f;
    public static readonly IReadOnlyList<float> BlackfireHypernovasAt = [B + 18.53f, B + 20.13f, B + 21.71f, B + 23.28f];
    public const float BlackfireStackAt = B + 20.40f;
    public const float BlackfireTargetable = B + 22.62f;

    public const int LiquidHellDrops = 5;
    public const float LiquidHellApart = 1.16f;
    public const float HypernovaPuddleAfter = 1.04f;
    public const float TowerRadius = 14f;
    public static readonly IReadOnlyList<float> TowersOffNael = [45f, 135f, 225f, 315f];

    // A tower left empty as its bar ends brings Megaflare Strike 1.39 s on, once whatever how many were.
    public const float MegaflareStrikeAfter = 1.39f;

    // A Hypernova puddle bleeds whoever stands in it, and kills one still in it a second later.
    public static readonly UcobPuddles.Kind HypernovaPuddle = new(EObjId.Hypernova, Radius: 5f, Lasts: 14.8f,
        StatusId.Bleeding, StatusFor: 15f, KillsAfter: 1.0f, Arg2Base: 0x20, Death: "stood in a Hypernova puddle");

    // UNVERIFIED: when Nael and Twintania leave.
    private const float BlackfireTheyLeaveAt = B + 24.5f;

    private void Blackfire()
    {
        var naelBearing = 45f * (int)state.BlackfireNaelSpot;
        Trio(B, ActionId.BlackfireTrio, () => BlackfireSpots(naelBearing), BlackfireTheyLeaveAt);
        var aim = Vector3.Zero;
        world.Events.Add(BlackfireDiveMarkerAt, () =>
        {
            if (LivingOrNext(state.BlackfireDive) is not { } marked) return;
            marked.AttachLockonVfx(LockonId.MegaflareDive);
            aim = marked.Position with { Y = 0f };
        });
        for (var drop = 0; drop < LiquidHellDrops; drop++) world.Events.Add(BlackfireLiquidHellsAt + drop * LiquidHellApart, LiquidHell);
        world.Events.Add(BlackfireDiveBarAt, () =>
        {
            bahamut?.Face(aim);
            bahamut?.Cast(Actions.MegaflareDive);
        });
        world.Events.Add(BlackfireBeamAt, () =>
        {
            if (nael is { } her && LivingOrNext(state.BlackfireBeam) is { } target) her.Cast(Actions.ThermionicBeam, target);
        });
        world.Events.Add(BlackfireTowerBarsAt, () => Towers(TowersOffNael.Select(off => (Compass(TowerRadius, naelBearing + off), naelBearing + off)),
            MegaflareStrikeAfter));
        world.Events.Add(BlackfireMarkersAt, () => Lockon(state.BlackfireMarked, LockonId.MegaflareStack));
        for (var nova = 0; nova < BlackfireHypernovasAt.Count; nova++)
        {
            var seat = state.BlackfireHypernovas[nova];
            world.Events.Add(BlackfireHypernovasAt[nova], () => Hypernova(seat));
        }
        world.Events.Add(BlackfireStackAt, () => MegaflareStack(state.BlackfireStackOn));
        world.Events.Add(BlackfireTargetable, () => BackToTheMiddle(PartyRole.OffTank));
    }

    public static (Placement Bahamut, Placement Nael, Placement Twintania) BlackfireSpots(float naelBearing)
        => (OnTheRim(Geometry.P3RimRadius, naelBearing + 225f),
            OnTheRim(Geometry.P3RimRadius, naelBearing),
            OnTheRim(Geometry.P3RimRadius, naelBearing + 90f));

    public static IReadOnlyList<Vector3> BlackfireTowers(float naelBearing)
        => TowersOffNael.Select(off => Compass(TowerRadius, naelBearing + off)).ToList();

    private void LiquidHell()
    {
        if (twintania is not { } her) return;
        var farthest = world.Party.ActiveMembers().Where(member => member.IsAlive()).MaxBy(member => Flat(member.Position, her.Position));
        if (farthest is not null) state.LiquidHell.Drop(world, her, farthest);
    }

    // Each tower facing out from the middle; any left empty as its bar ends brings one Megaflare Strike.
    private void Towers(IEnumerable<(Vector3 Spot, float Bearing)> towers, float strikeAfter)
    {
        var struck = false;
        void Empty()
        {
            if (struck) return;
            struck = true;
            world.Events.Add(strikeAfter, () => bahamut?.CastFromHelper(Actions.MegaflareStrike, at: new Placement(Vector3.Zero, 0f)));
        }

        foreach (var (spot, bearing) in towers)
            bahamut?.CastFromHelper(Actions.MegaflareTower(Empty), spot, at: new Placement(spot, HeadingTo(bearing)));
    }

    // Where its player stands as it lands, a puddle there a second later. UNVERIFIED: who it picks.
    private void Hypernova(PartyRole seat)
    {
        if (nael is not { } her || LivingOrNext(seat) is not { } target) return;
        var spot = target.Position with { Y = 0f };
        state.HypernovaAims.Add((spot, world.Events.Elapsed));
        her.Cast(Actions.Hypernova, spot);
        var puddles = state.Hypernovas;
        world.Events.Add(HypernovaPuddleAfter, () => puddles.Show(world, spot));
    }
}
