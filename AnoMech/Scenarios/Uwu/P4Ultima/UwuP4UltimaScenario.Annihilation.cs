using System.Collections.Generic;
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

// Ultimate Annihilation and the short active phase after it, on the part's clock (3 s before the cast): Ultima north,
// Garuda south, Ifrit and Titan on the south corners. Flaming Crush on a DPS, three Weights of the Land, Garuda's two
// Eyes of the Storm and two Mesohighs, which take Thermal Low off whoever they land on, Inferno Howl's Searing Wind on a
// healer, four Aetheroplasm orbs at Ultima's east foot, two Feather Rains, Ifrit's dash and its afterburns, Titan's
// Landslides and Tank Purge; then Ultima back in the middle, an Eye and Homing Lasers on the off tank.
public sealed partial class UwuP4UltimaScenario
{
    public const float WeightRadius = 6f;
    public const float EyeOfTheStormInner = 12f;
    public const float EyeOfTheStormOuter = 25f;
    public const float SearingWindRadius = 14f;
    public const float MesohighRadius = 3f;
    public const float OrbBlastRadius = 6f;
    public const float OrbTouch = 1.5f;
    public const float HomingLasersRadius = 4f;
    public static readonly Vector2 OrbSpawn = new(2f, -4f);
    public static readonly Vector2 UltimaNorth = new(0f, -10f);
    public static readonly Vector2 GarudaSouth = new(0f, 19.5f);
    public static readonly Vector2 SouthWestCorner = new(-13.7f, 13.7f);
    public static readonly Vector2 SouthEastCorner = new(13.7f, 13.7f);
    public static readonly int[] OrbsNeed = [2, 2, 1, 1];
    private const float OrbArms = 0.8f;
    private const float OrbTetherAfterPop = 0.97f;
    private const float OrbTetherLasts = 3.07f;
    // UNVERIFIED: whom an orb nobody popped goes after, and how fast.
    private const float OrbChasesAfter = 3.2f;
    private const float OrbChaseSpeed = 1.9f;
    private const float OrbBurstsAfter = 5.85f;
    private const float ThermalHighLasts = 3f;
    private const float SearingWindLasts = 30f;
    // The pulls show no swing from his cast until he leaves the north, and his first as he turns targetable in the middle.
    private const float AnnihilationUltimaLeaves = 47.23f;
    private const float SwingsAsHeReturns = 0.02f;

    private static readonly PartyRole[] ThermalLowHolders = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.PhysRangedDps];

    private readonly List<SimEnemy> unpoppedOrbs = [];
    private readonly Dictionary<SimEnemy, int> orbNeeds = [];
    private SimTether? mesohigh;
    private PartyRole? mesohighLanded;

    public static Vector2 AnnihilationIfrit(bool southWest) => southWest ? SouthWestCorner : SouthEastCorner;

    public static Vector2 AnnihilationTitan(bool ifritSouthWest) => ifritSouthWest ? SouthEastCorner : SouthWestCorner;

    private void Annihilation(float s)
    {
        unpoppedOrbs.Clear();
        orbNeeds.Clear();
        mesohigh = null;
        mesohighLanded = null;
        var ifritAt = AnnihilationIfrit(state.AnnihilationIfritSouthWest);
        var titanAt = AnnihilationTitan(state.AnnihilationIfritSouthWest);

        When(s + 3.00f, () =>
        {
            ultima?.Follow(null);
            ultima?.Cast(ActionId.UltimateAnnihilation, animationLock: 4.5f);
        });
        When(s + 10.43f, () => ultima?.SetTargetable(false));
        When(s + 10.52f, () => WarpOut(ultima));
        When(s + 12.57f, () =>
        {
            Place(ultima, UltimaNorth, 0f);
            Place(garuda, GarudaSouth, FacingCentre(GarudaSouth));
            Place(ifrit, ifritAt, FacingCentre(ifritAt));
            Place(titan, titanAt, FacingCentre(titanAt));
            ForewarnTheDash(ifritAt, s);
        });
        When(s + 12.66f, () =>
        {
            foreach (var boss in new[] { ultima, garuda, ifrit, titan }) WarpIn(boss);
        });
        When(s + 14.71f, () =>
        {
            TargetableOn(PartyRole.MainTank);
            autos.HoldUntil(s + AnnihilationUltimaLeaves + 0.1f);
            Lockon(Get(state.FlamingCrushDps), LockonId.FlamingCrush);
        });
        When(s + 14.80f, () => titan?.Cast(ActionId.WeightOfTheLandTitan, animationLock: 2.1f));
        When(s + 14.80f, () => WeightOfTheLand(0));
        When(s + 14.82f, () => garuda?.PlayActionTimeline(TimelineId.Garuda1411));
        When(s + 17.83f, () => WeightOfTheLand(1));
        When(s + 17.92f, TetherMesohigh);
        When(s + 17.96f, EyeOfTheStorm);
        When(s + 18.82f, UltimaSelf);
        When(s + 19.43f, () => WarpOut(titan));
        When(s + 19.84f, FlamingCrush);
        When(s + 20.82f, () => WeightOfTheLand(2));
        When(s + 20.72f, () => Orb(0));
        When(s + 21.93f, InfernoHowl);
        When(s + 23.00f, ResolveMesohigh);
        When(s + 24.79f, () =>
        {
            if (Get(state.SearingWindHealer) is { } healer && healer.IsAlive())
                healer.AddStatus(StatusId.SearingWind, SearingWindLasts, sourceObject: ifrit?.GameObjectId ?? default);
        });
        When(s + 24.95f, UltimaSelf);
        When(s + 25.10f, () => FliesOff(garuda));
        FeatherRain(() => garuda, s + 25.10f, s + 26.61f, state.AnnihilationFeatherRains[0], spared: () => mesohighLanded);
        When(s + 26.87f, () => Orb(1));
        When(s + 27.60f, () => WarpIn(titan));
        // UNVERIFIED when he turns back from the healer he howled at: the pulls only show the dash aimed at the centre.
        When(s + 29.15f, () =>
        {
            ifrit?.Face(Vector3.Zero);
            ifrit?.Cast(Actions.CrimsonCyclone);
        });
        When(s + 29.86f, SearingWind);
        When(s + 30.75f, () => TitanLandslide(aim: null, forewarned: true));
        When(s + 31.03f, UltimaSelf);
        When(s + 33.25f, () => WarpIn(garuda));
        When(s + 32.99f, () => Orb(2));
        When(s + 34.27f, () => Afterburns(ifritAt));
        When(s + 34.98f, EyeOfTheStorm);
        When(s + 35.34f, TetherMesohigh);
        When(s + 35.87f, SearingWind);
        When(s + 37.07f, () => WarpOut(titan));
        When(s + 37.17f, UltimaSelf);
        When(s + 39.21f, () => ultima?.Cast(Actions.TankPurge));
        When(s + 39.07f, () => Orb(3));
        When(s + 40.42f, ResolveMesohigh);
        When(s + 41.89f, SearingWind);
        When(s + 42.51f, () => FliesOff(garuda));
        FeatherRain(() => garuda, s + 42.51f, s + 44.02f, state.AnnihilationFeatherRains[1], spared: () => null);
        When(s + AnnihilationUltimaLeaves, () => ultima?.SetTargetable(false));
        When(s + 47.32f, () => WarpOut(ultima));
        When(s + 47.90f, SearingWind);
        When(s + 49.41f, () => Place(ultima, Vector2.Zero, 0f));
        When(s + 49.50f, () => WarpIn(ultima));
        When(s + 51.54f, () =>
        {
            TargetableOn(PartyRole.MainTank);
            autos.HoldUntil(world.Events.Elapsed + SwingsAsHeReturns);
        });
        When(s + 51.76f, () => ultima?.MoveTo(new Vector3(0f, 0f, -2.8f), 3f, System.MathF.PI));
        When(s + 51.99f, EyeOfTheStorm);
        When(s + 53.90f, SearingWind);
        When(s + 55.70f, () => HomingLasers(PartyRole.OffTank));
    }

    private void GiveThermalLow()
    {
        foreach (var role in ThermalLowHolders) Get(role)?.AddStatus(StatusId.ThermalLow);
    }

    private void UltimaSelf() => ultima?.Cast(ActionId.UltimaSelf, animationLock: 2.1f);

    // The party knows Ifrit's dash and its afterburns' lines once he stands in his corner, and Titan's lines from his.
    private void ForewarnTheDash(Vector2 ifritAt, float s)
    {
        state.AddRect(ifritAt, BearingOf(-ifritAt), CrimsonCycloneLength, CrimsonCycloneHalfWidth, s + 29.15f + ThreeSecondBarDecides);
        foreach (var edge in AfterburnEdges(ifritAt))
            state.AddRect(edge, BearingOf(-edge), CrimsonCycloneLength, CrossHalfWidth, s + 34.27f);
        if (titan is not null) AddTitansLines(Flat(titan.Position), titan.Rotation, s + 30.75f);
    }

    // From the south and from Ifrit's side.
    public static Vector2[] AfterburnEdges(Vector2 ifritAt) => [At(180f, CrossOut), At(ifritAt.X < 0f ? 270f : 90f, CrossOut)];

    private void Afterburns(Vector2 ifritAt)
    {
        foreach (var edge in AfterburnEdges(ifritAt))
            ifrit?.CastFromHelper(Actions.CrimsonCycloneAwaken, at: new Placement(Ground(edge), FacingCentre(edge)));
    }

    // UNVERIFIED why: the pulls never drop a weight on whoever holds Garuda's Mesohigh tether as a set is cast (the
    // ranged's 5 in 170 on the third set), so a set passes over the holder.
    private void WeightOfTheLand(int set)
    {
        var decides = world.Events.Elapsed + ThreeSecondBarDecides;
        var holder = (mesohigh?.B as ISimPartyMember)?.Role;
        var targets = state.Weights[set].Where(role => role != holder && Get(role) is { } member && member.IsAlive()).Take(WeightTargets);
        foreach (var role in targets)
        {
            if (Get(role) is not { } member) continue;
            CastOnLocation(titan, Actions.WeightOfTheLand, member.Position);
            state.AddCircle(Flat(member.Position), WeightRadius, decides);
        }
    }

    private void EyeOfTheStorm()
    {
        garuda?.CastFromHelper(Actions.EyeOfTheStorm, at: new Placement(Vector3.Zero, 0f));
        state.AddDonut(Vector2.Zero, EyeOfTheStormInner, EyeOfTheStormOuter, world.Events.Elapsed + ThreeSecondBarDecides);
    }

    private void FlamingCrush()
    {
        if (Get(state.FlamingCrushDps) is { } target && target.IsAlive()) ifrit?.Cast(Actions.FlamingCrush, target);
    }

    private void TetherMesohigh() => mesohigh = world.Tether(garuda, End.ClosestPlayer(), TetherId.Mesohigh);

    private void ResolveMesohigh()
    {
        if (mesohigh is not { B: { } holder } tether) return;
        mesohighLanded = (holder as ISimPartyMember)?.Role;
        garuda?.Cast(Actions.Mesohigh, holder);
        tether.Despawn();
        mesohigh = null;
    }

    private void InfernoHowl()
    {
        if (Get(state.SearingWindHealer) is not { } target || !target.IsAlive()) return;
        ifrit?.Face(target);
        ifrit?.Cast(Actions.InfernoHowl, target);
    }

    // From a helper on its holder, whom it spares.
    private void SearingWind()
    {
        if (Get(state.SearingWindHealer) is not { } holder || !holder.IsAlive() || !holder.HasStatus(StatusId.SearingWind)) return;
        ifrit?.CastFromHelper(Actions.SearingWind, holder, at: holder.Placement());
    }

    private void Orb(int index)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.Aetheroplasm,
                NameId: BNpcNameId.Aetheroplasm,
                LayoutId: BNpcLayoutId.Aetheroplasm,
                Level: Level,
                Targetable: false,
                EnemyList: EnemyListMode.Never,
                DisplayFlags: 0x40008,
                Placement: new Placement(Ground(OrbSpawn), 0f))) is not { } orb) return;
        orbNeeds[orb] = OrbsNeed[index];
        When(OrbArms, () => unpoppedOrbs.Add(orb));
        When(OrbChasesAfter, () =>
        {
            if (unpoppedOrbs.Contains(orb) && Get(Rolled(state.OrbChaseRolls[index])) is { } chased) orb.Follow(chased, OrbChaseSpeed);
        });
        When(OrbBurstsAfter, () => PopOrb(orb));
    }

    private void TouchTheOrbs()
    {
        foreach (var orb in unpoppedOrbs.ToList())
        {
            if (!orb.IsActive) unpoppedOrbs.Remove(orb);
            else if (party.Find.InsideCircle(orb.Position, OrbTouch).Count > 0) PopOrb(orb);
        }
    }

    private void PopOrb(SimEnemy orb)
    {
        if (!unpoppedOrbs.Remove(orb)) return;
        orb.StopMoving();
        orb.Cast(Actions.Aetheroplasm);
    }

    private void OrbWentOff(ActionResolved resolved)
    {
        if (resolved.Caster is SimEnemy orb && orbNeeds.Remove(orb, out var needs) && resolved.Hits.Count < needs)
            world.Fail($"An Aetheroplasm went off on {resolved.Hits.Count}; it needs {needs}");
        foreach (var hit in resolved.Hits)
            When(OrbTetherAfterPop, () => world.Tether(hit, ultima, TetherId.Aetheroplasm, OrbTetherLasts));
    }

    private void ThermalLowCleansed(StatusLost lost)
    {
        lost.Holder.AddStatus(StatusId.ThermalHigh, ThermalHighLasts, sourceObject: garuda?.GameObjectId ?? default);
        if (!party.ActiveMembers().Any(member => member != lost.Holder && member.IsAlive() && member.HasStatus(StatusId.ThermalLow)))
            world.Fail("Every Thermal Low was cleansed");
    }
}
