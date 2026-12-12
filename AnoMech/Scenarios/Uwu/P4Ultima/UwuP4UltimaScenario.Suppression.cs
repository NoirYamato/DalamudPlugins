using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// Ultimate Suppression, on the part's clock (3 s before the cast): Ultima north-east, Garuda north-west, Ifrit south-east,
// Titan south-west and the sisters either side of the middle. Ifrit's Eruptions under two players and the gaoled one,
// Titan's gaol, the sisters' Mistral Songs at two marked players and Garuda's own, four Razor Plumes circling the arena,
// the Light Pillar chasing its player, three Aetherochemical Lasers, two Feather Rains, then Landslides, a Mesohigh,
// Flaming Crush, Tank Purge, the plumes' Featherlances with a third Feather Rain, and Ultima's Ultima against the tank
// limit break 3.
public sealed partial class UwuP4UltimaScenario
{
    public static readonly Vector2 UltimaNorthEast = new(13.7f, -13.7f);
    public static readonly Vector2 GarudaNorthWest = new(-13.7f, -13.7f);
    public static readonly Vector2 IfritSouthEast = new(13.7f, 13.7f);
    public static readonly Vector2 TitanSouthWest = new(-13.7f, 13.7f);
    public static readonly Vector2 SuparnaSuppression = new(-6f, -6f);
    public static readonly Vector2 ChiradaSuppression = new(6f, 6f);
    public static readonly Vector2[] RazorPlumeSpots = [new(12f, 12f), new(-12f, 12f), new(12f, -12f), new(-12f, -12f)];
    public const float LaserHalfWidth = 4f;
    public const float LaserLength = 40f;
    public const float LightPillarRadius = 3f;
    public const float LightPillarStep = 3f;
    public static readonly Vector2 UltimaForTheSecondUltima = Vector2.Zero;
    public const float SuppressionUltimaCast = 50.80f;
    public const float SecondUltimaTargetable = 50.70f;
    // His clear swung first 10.1 s after the second Ultima turned targetable, and not once from the cast before it.
    // UNVERIFIED in the one other pull that got that far.
    public const float SecondUltimaFirstSwing = 10.1f;

    private readonly Dictionary<SimEnemy, Vector3> razorPlumes = [];
    private readonly HashSet<SimEnemy> razorPlumesFired = [];
    private float? razorPlumesCircling;
    private bool razorPlumesCut;
    private Vector3 lightPillarAt;

    private void Suppression(float s)
    {
        razorPlumes.Clear();
        razorPlumesFired.Clear();
        razorPlumesCircling = null;
        razorPlumesCut = false;
        mesohigh = null;

        // UNVERIFIED: that the gauge is full again by the second Ultima.
        When(s, () => limitBreaks?.SetGauge(TopP6LimitBreaks.Bars));
        When(s + 3.00f, () =>
        {
            ultima?.Cast(ActionId.UltimateSuppression, animationLock: 4.5f);
            autos.HoldUntil(s + SecondUltimaTargetable + SecondUltimaFirstSwing);
        });
        When(s + 10.52f, () => ultima?.SetTargetable(false));
        When(s + 10.57f, () => WarpOut(ultima));
        When(s + 12.58f, () =>
        {
            Place(ultima, UltimaNorthEast, FacingCentre(UltimaNorthEast));
            Place(garuda, GarudaNorthWest, FacingCentre(GarudaNorthWest));
            Place(ifrit, IfritSouthEast, FacingCentre(IfritSouthEast));
            Place(titan, TitanSouthWest, FacingCentre(TitanSouthWest));
            suparna ??= SpawnSister(BNpcNameId.Suparna, BNpcLayoutId.Suparna, SuparnaSuppression);
            chirada ??= SpawnSister(BNpcNameId.Chirada, BNpcLayoutId.Chirada, ChiradaSuppression);
            Place(suparna, SuparnaSuppression, FacingCentre(SuparnaSuppression));
            Place(chirada, ChiradaSuppression, FacingCentre(ChiradaSuppression));
        });
        When(s + 12.68f, () =>
        {
            foreach (var boss in new[] { ultima, garuda, ifrit, titan, suparna, chirada }) WarpIn(boss);
        });
        When(s + 14.83f, () =>
        {
            garuda?.PlayActionTimeline(TimelineId.RazorPlume);
            ifrit?.Cast(ActionId.EruptionIfrit, animationLock: 2.4f);
        });
        SuppressionEruptions(s + 14.83f, gaoledToo: true);
        SuppressionEruptions(s + 16.83f, gaoledToo: true);
        SuppressionEruptions(s + 18.85f, gaoledToo: false);
        SuppressionEruptions(s + 20.85f, gaoledToo: false);
        When(s + 15.77f, () =>
        {
            foreach (var marked in state.MistralSongs) Lockon(Get(marked), LockonId.MistralSong);
        });
        When(s + 16.83f, () => titan?.Cast(Actions.RockThrow, Get(state.Gaoled)));
        When(s + 18.37f, SpawnTheRazorPlumes);
        When(s + 18.97f, () => WarpOut(titan));
        When(s + 19.78f, () => WarpOut(ifrit));
        When(s + 20.85f, () => ultima?.Cast(ActionId.LightPillarUltima, animationLock: 2.1f));
        When(s + 20.97f, () =>
        {
            chirada?.Cast(Actions.MistralSongSuparnaChirada, Get(state.MistralSongs[0]));
            suparna?.Cast(Actions.MistralSongSuparnaChirada, Get(state.MistralSongs[1]));
        });
        When(s + 21.10f, () =>
        {
            garuda?.Face(Get(state.GarudaSongAt));
            garuda?.Cast(Actions.MistralSong);
        });
        When(s + 21.78f, Gaol);
        When(s + 23.03f, () =>
        {
            FliesOff(chirada);
            FliesOff(suparna);
        });
        FeatherRain(() => garuda, s + 23.03f, s + 24.57f, state.SuppressionFeatherRains[0]);
        When(s + 23.10f, () => razorPlumesCircling = 0f);
        GraniteGaol(s);
        When(s + 24.97f, () => FliesOff(garuda));
        FeatherRain(() => garuda, s + 24.97f, s + 26.50f, state.SuppressionFeatherRains[1]);
        Laser(0, s + 24.97f);
        LightPillar(s + 24.97f, onTheTarget: true);
        foreach (var at in new[] { 26.00f, 26.95f, 27.97f, 28.97f, 29.97f }) LightPillar(s + at);
        Laser(1, s + 29.10f);
        When(s + 31.08f, () =>
        {
            WarpIn(garuda);
            WarpIn(titan);
        });
        When(s + 31.97f, () => WarpIn(ifrit));
        Laser(2, s + 33.23f);
        When(s + 33.17f, TetherMesohigh);
        When(s + 33.34f, () => TitanLandslide(Get(state.SuppressionLandslideAt)?.Position));
        When(s + 34.00f, () => Lockon(Get(state.SuppressionCrushDps), LockonId.FlamingCrush));
        When(s + 38.22f, ResolveMesohigh);
        When(s + 39.10f, () =>
        {
            if (Get(state.SuppressionCrushDps) is { } target && target.IsAlive()) ifrit?.Cast(Actions.FlamingCrush, target);
        });
        When(s + 40.45f, () => ultima?.Cast(Actions.TankPurge));
        When(s + 41.20f, () => WarpOut(ifrit));
        When(s + 41.38f, () =>
        {
            foreach (var plume in razorPlumes.Keys) FireFeatherlance(plume);
            FliesOff(garuda);
        });
        FeatherRain(() => garuda, s + 41.38f, s + 42.88f, state.SuppressionFeatherRains[2]);
        When(s + 41.65f, () => WarpOut(titan));
        When(s + 43.47f, () => razorPlumesCut = true);
        When(s + 46.53f, () =>
        {
            ultima?.SetTargetable(false);
            WarpOut(ultima);
        });
        When(s + 48.60f, () => Place(ultima, UltimaForTheSecondUltima, 0f));
        When(s + 48.69f, () => WarpIn(ultima));
        When(s + SecondUltimaTargetable, () => TargetableOn(PartyRole.MainTank));
        When(s + SuppressionUltimaCast, () => ultima?.Cast(ActionId.Ultima, animationLock: 2.1f));
        When(s + SuppressionUltimaCast + UltimaDecides, UltimaLands);
        When(s + 53.37f, () =>
        {
            foreach (var plume in razorPlumes.Keys) plume.Despawn();
            razorPlumes.Clear();
        });
    }

    private void SuppressionEruptions(float at, bool gaoledToo)
    {
        When(at, () =>
        {
            var decides = world.Events.Elapsed + ThreeSecondBarDecides;
            foreach (var role in gaoledToo ? [.. state.Eruptions, state.Gaoled] : state.Eruptions)
            {
                if (Get(role) is not { } bait || !bait.IsAlive()) continue;
                CastOnLocation(ifrit, Actions.EruptionPuddle, bait.Position);
                state.AddCircle(Flat(bait.Position), EruptionRadius, decides);
            }
        });
    }

    private void Gaol()
    {
        if (Get(state.Gaoled) is not { } jailed) return;
        jailed.SetTargetable(false);
        jailed.AddStatusParam(StatusId.Fetters, 0);
        jailed.StopMoving();
    }

    // The gaol breaks just before its Granite Impact goes off: no health is played.
    private void GraniteGaol(float s)
    {
        SimEnemy? gaol = null;
        When(s + 23.17f, () =>
        {
            if (Get(state.Gaoled) is not { } jailed) return;
            gaol = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.GraniteGaol,
                NameId: BNpcNameId.GraniteGaol,
                LayoutId: BNpcLayoutId.GraniteGaol,
                Level: Level,
                Targetable: false,
                EnemyList: EnemyListMode.Manual,
                Visibility: SpawnVisibility.HiddenUntilPopIn,
                Engaged: false,
                Placement: new Placement(jailed.Position, 0f)));
        });
        When(s + 23.85f, () => gaol?.ActorControl.PopIn());
        When(s + 23.92f, () =>
        {
            gaol?.SetVisibleInEnemyList(true);
            gaol?.SetTargetable(true);
            gaol?.Cast(Actions.GraniteImpactShort);
        });
        When(s + 30.50f, () =>
        {
            if (Get(state.Gaoled) is { } jailed)
            {
                jailed.SetTargetable(true);
                jailed.RemoveStatus(StatusId.Fetters);
            }
            gaol?.Defeat();
        });
    }

    private void SpawnTheRazorPlumes()
    {
        foreach (var spot in RazorPlumeSpots)
        {
            var at = Ground(spot);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.RazorPlume,
                    NameId: BNpcNameId.RazorPlume,
                    LayoutId: BNpcLayoutId.RazorPlume,
                    Level: Level,
                    Targetable: false,
                    EnemyList: EnemyListMode.Never,
                    DisplayFlags: 0x40008,
                    Engaged: false,
                    Placement: new Placement(at, 0f),
                    InitialModeAttributeFlags: 0x0)) is { } plume)
                razorPlumes[plume] = at;
        }
    }

    // Retail walks the plumes with a stream of moves, so each walks toward a point a little ahead on its circle.
    private void CircleTheRazorPlumes(float delta)
    {
        if (razorPlumesCircling is not { } circling) return;
        const float lead = 0.5f;
        razorPlumesCircling = circling += delta;
        var fraction = float.Min((circling + lead) / Duration.RazorPlumeCircling, 1f);
        foreach (var (plume, start) in razorPlumes)
        {
            var speed = float.Abs(Geometry.RazorPlumeRotation) * new Vector2(start.X, start.Z).Length() / Duration.RazorPlumeCircling;
            plume.MoveTo(new Placement(start, 0f).RotateAroundOrigin(fraction * Geometry.RazorPlumeRotation).Position, speed);
        }
        if (fraction >= 1f) razorPlumesCircling = null;
    }

    private void TouchTheRazorPlumes()
    {
        if (razorPlumes.Count == 0 || razorPlumesCut) return;
        foreach (var plume in razorPlumes.Keys)
            if (party.ActiveMembers().Any(member => member.IsAlive() && Apart(plume, member) <= plume.HitboxRadius + member.HitboxRadius))
                FireFeatherlance(plume);
    }

    private static float Apart(SimCharacter a, SimCharacter b) => Vector2.Distance(Flat(a.Position), Flat(b.Position));

    private void FireFeatherlance(SimEnemy plume)
    {
        if (razorPlumesFired.Add(plume)) plume.Cast(Actions.Featherlance);
    }

    // The first puddle drops on its player; each after it 3 y toward where that player then stands, or on them when closer.
    private void LightPillar(float at, bool onTheTarget = false)
    {
        When(at, () =>
        {
            if (Get(state.LightPillar) is not { } target) return;
            var aim = target.Position;
            lightPillarAt = onTheTarget || Vector3.Distance(lightPillarAt, aim) < LightPillarStep
                ? aim
                : new Placement(lightPillarAt, 0f).Face(aim).MoveForward(LightPillarStep).Position;
            ultima?.CastFromHelper(Actions.LightPillarCircle, lightPillarAt, at: OnLocation(lightPillarAt));
            state.AddCircle(Flat(lightPillarAt), LightPillarRadius, world.Events.Elapsed);
        });
    }

    private void Laser(int index, float at)
    {
        When(at, () =>
        {
            var laser = Actions.AetherochemicalLaserById(state.Lasers[index]);
            ultima?.Cast(laser);
            var turn = state.Lasers[index] switch
            {
                ActionId.AetherochemicalLaserRight => 45f,
                ActionId.AetherochemicalLaserLeft => -45f,
                _ => 0f,
            };
            state.AddRect(UltimaNorthEast, BearingOf(-UltimaNorthEast) + turn, LaserLength, LaserHalfWidth, world.Events.Elapsed + ThreeSecondBarDecides);
        });
    }

    private void SisterLeavesAWhirlwind(ActionResolved resolved)
    {
        if (resolved.Hits is not [var front, ..] || resolved.Caster is not SimEnemy sister || (sister != chirada && sister != suparna)) return;
        var at = front.Position;
        When(3.1f, () => sister.CastFromHelper(Actions.GreatWhirlwind, at, at: OnLocation(at)));
    }
}
