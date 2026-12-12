using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// Aetheric Boom and the Primal Roulette, on the part's clock (3 s before Aetheric Boom's cast): Ultima in the middle
// knocks everyone out, three players get a Viscous Aetheroplasm each, bursting 20 s apart, and Ultima calls the
// primals to the middle one by one, a 20 s slot each: Ifrit dashes from the south and east and casts Hellfire; Garuda
// turns her Wicked Wheel, then her Tornado, casts Aerial Blast and leaves a Feather Rain; Titan drops three Weights of
// the Land and casts Earthen Fury. Then Ultima steps north and falls, as he did on the user's clear. Ultima can be
// targeted throughout and swings at his target.
public sealed partial class UwuP4UltimaScenario
{
    public const float BoomCast = 3f;
    public const float BoomDecides = 3.7f;
    public const float RouletteViscousAt = BoomCast + 25.20f;
    // From the Viscous's cast: its statuses land 0.76 s on and run out 12, 32 and 52 s after.
    public const float RouletteViscousLands = 0.76f;
    public static readonly float[] RouletteViscousLasts = [12f, 32f, 52f];
    public static readonly float[] RouletteSlots = [BoomCast + 27.30f, BoomCast + 47.43f, BoomCast + 67.55f];
    public const float SlotLength = 20.13f;
    public static readonly Vector2 UltimaForHisFall = new(0f, -12f);
    public const float UltimaLeavesForHisFall = BoomCast + 87.63f;
    public const float UltimaFalls = BoomCast + 106.05f;

    // On a slot's clock, from Ultima's call.
    public const float PrimalArrives = 4.03f;
    public const float IfritDashes = 6.21f;
    public const float HellfireAt = 14.25f;
    public const float WickedWheelAt = 6.25f;
    public const float WickedTornadoAt = 11.33f;
    public const float AerialBlastAt = 13.11f;
    public const float RouletteFeatherRainAt = 22.75f;
    public const float RouletteFeatherRainTargets = 1.51f;
    public static readonly float[] RouletteWeights = [4.10f, 7.10f, 10.10f];
    public const float TitanShowsAt = 11.10f;
    public const float EarthenFuryAt = 13.25f;
    // UNVERIFIED: when each primal leaves the middle; the logs read so far show only their arrival.
    public const float PrimalLeaves = 18.6f;
    public const float CrimsonCycloneDecides = 2.7f;
    public static readonly Vector2[] RouletteDashes = [At(180f, EdgeOfTheArena), At(90f, EdgeOfTheArena)];
    public const float EdgeOfTheArena = 19.5f;

    private void AethericBoom(float s)
    {
        When(s + BoomCast, () => ultima?.Cast(Actions.AethericBoom));
        When(s + RouletteViscousAt, RouletteViscous);
        for (var slot = 0; slot < RouletteSlots.Length; slot++)
        {
            var t = s + RouletteSlots[slot];
            switch (state.Roulette[slot])
            {
                case UwuP4Primal.Ifrit:
                    IfritsSlot(t);
                    break;
                case UwuP4Primal.Garuda:
                    GarudasSlot(t);
                    break;
                default:
                    TitansSlot(t);
                    break;
            }
        }
        When(s + UltimaLeavesForHisFall, () =>
        {
            ultima?.SetTargetable(false);
            WarpOut(ultima);
        });
        When(s + UltimaLeavesForHisFall + 2.15f, () => Place(ultima, UltimaForHisFall, 0f));
        When(s + UltimaLeavesForHisFall + 2.24f, () => WarpIn(ultima));
        When(s + UltimaLeavesForHisFall + 4.30f, () => TargetableOn(PartyRole.MainTank));
        When(s + UltimaLeavesForHisFall + 4.39f, () => ultima?.Cast(ActionId.UltimaAfterRoulette, animationLock: 0.6f));
        When(s + UltimaFalls, () => ultima?.Defeat());
    }

    private void RouletteViscous()
    {
        var holders = state.RouletteViscous.Select(role => Get(role)).ToList();
        foreach (var holder in holders.Where(holder => holder is { } h && h.IsAlive()))
            ultima?.Cast(Actions.ViscousAetheroplasmRoulette, holder);
        When(RouletteViscousLands, () =>
        {
            for (var i = 0; i < holders.Count; i++)
                if (holders[i] is { } holder && holder.IsAlive())
                    holder.AddStatus(StatusId.ViscousAetheroplasm, RouletteViscousLasts[i], sourceObject: ultima?.GameObjectId ?? default);
        });
    }

    private void IfritsSlot(float t)
    {
        When(t, () => ultima?.Cast(ActionId.PostUltimatePredation2, animationLock: 2.1f));
        When(t + PrimalArrives, () =>
        {
            Place(ifrit, Vector2.Zero, 0f);
            WarpIn(ifrit);
            foreach (var edge in RouletteDashes)
            {
                if (SpawnIfritsClone(edge) is not { } clone) continue;
                clone.PlayActionTimeline(ActionTimelineId.WarpEnd);
                When(IfritDashes - PrimalArrives, () => clone.Cast(Actions.CrimsonCyclone));
                When(IfritDashes - PrimalArrives + IfritLeavesAfterHisDash, () => clone.Despawn());
            }
        });
        When(t + IfritDashes, () =>
        {
            foreach (var edge in RouletteDashes)
                state.AddRect(edge, BearingOf(-edge), CrimsonCycloneLength, CrimsonCycloneHalfWidth, world.Events.Elapsed + CrimsonCycloneDecides);
        });
        When(t + HellfireAt, () => ifrit?.Cast(Actions.Hellfire));
        When(t + PrimalLeaves, () => WarpOut(ifrit));
    }

    private SimEnemy? SpawnIfritsClone(Vector2 edge) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Ifrit,
            NameId: BNpcNameId.Ifrit,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Ground(edge), FacingCentre(edge)),
            Statuses: WokenAtSpawn(isUltima: false),
            AnimationState: AwakenedAnimationState));

    private void GarudasSlot(float t)
    {
        When(t, () => ultima?.Cast(ActionId.PostUltimatePredation1, animationLock: 2.1f));
        When(t + PrimalArrives, () =>
        {
            Place(garuda, Vector2.Zero, 0f);
            WarpIn(garuda);
        });
        When(t + WickedWheelAt, () =>
        {
            garuda?.Cast(Actions.WickedWheelAwaken);
            state.AddCircle(Vector2.Zero, WickedWheelRadius, world.Events.Elapsed + CrimsonCycloneDecides);
            state.AddDonut(Vector2.Zero, WickedWheelRadius, WickedTornadoOuter, world.Events.Elapsed + WickedTornadoAt - WickedWheelAt);
        });
        When(t + WickedTornadoAt, () => garuda?.CastFromHelper(Actions.WickedTornado, at: new Placement(Vector3.Zero, 0f)));
        When(t + AerialBlastAt, () => garuda?.Cast(Actions.AerialBlast));
        When(t + RouletteFeatherRainAt - RouletteFeatherRainTargets, () => FliesOff(garuda));
        FeatherRain(() => garuda, t + RouletteFeatherRainAt - RouletteFeatherRainTargets, t + RouletteFeatherRainAt, state.RouletteFeatherRain);
    }

    private void TitansSlot(float t)
    {
        When(t, () => ultima?.Cast(ActionId.PostUltimatePredation3, animationLock: 2.1f));
        When(t + PrimalArrives, () => Place(titan, Vector2.Zero, 0f));
        foreach (var at in RouletteWeights) When(t + at, WeightsOnEveryone);
        When(t + TitanShowsAt, () => WarpIn(titan));
        When(t + EarthenFuryAt, () => titan?.Cast(Actions.EarthenFury));
        When(t + PrimalLeaves, () => WarpOut(titan));
    }

    // UNVERIFIED: that each Weight of the Land drops under every player.
    private void WeightsOnEveryone()
    {
        var decides = world.Events.Elapsed + ThreeSecondBarDecides;
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
        {
            CastOnLocation(titan, Actions.WeightOfTheLand, member.Position);
            state.AddCircle(Flat(member.Position), WeightRadius, decides);
        }
    }
}
