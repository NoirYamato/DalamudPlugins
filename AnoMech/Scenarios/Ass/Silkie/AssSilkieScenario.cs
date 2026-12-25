using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.Silkie.AssSilkieConstants;

namespace AnoMech.Scenarios.Ass.Silkie;

// The whole of Silkie on the fight's clock, from the pull to the last Total Wash; the two soaps and the enrage after it are
// not played.
public sealed class AssSilkieScenario : IScenario, IStartsFromAPart
{
    public string Name => "Silkie";
    public IPhase Phase => AssZone.Silkie;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AssSilkieParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AssSilkieSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AssSilkiePartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];
    private static readonly PartyRole[] TheTankLast = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MainTank];

    private const float RunsAt = 8f;
    private const float FirstSwing = 3.9f;

    private static readonly Placement InTheMiddle = new(Vector3.Zero, MathF.PI);
    private static readonly Placement InTheNorth = new(new Vector3(0f, 0f, -15f), MathF.PI);
    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), 0f);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AssSilkieState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private AssLineSign sign = null!;
    private SimEnemy? silkie;
    private bool follows;

    internal AssSilkieState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AssSilkieState(world.Rng.Fork("ass-silkie"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AssSilkieActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => silkie, AssSilkieActions.Attack,
            firstSwingAfter: state.StartsWith == AssSilkiePart.Pull ? FirstSwing : BossAutoAttacks.Every);

        silkie = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Silkie, NameId: BNpcNameId.Silkie, Level: Level, Targetable: true,
            Placement: state.StartsWith switch
            {
                AssSilkiePart.Pull => WaitsForThePull,
                AssSilkiePart.LastTethers => InTheNorth,
                _ => InTheMiddle,
            }));
        state.Silkie = silkie;
        sign = new AssLineSign(world);
        sign.Come();
        if (selectedAi is { } strat) ((IScenarioAi<AssSilkieState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, state.StartsWith is AssSilkiePart.FirstPuffs or AssSilkiePart.LastTethers ? StandStill : Follow);
        Suds(9.00f, AssSuds.Yellow);
        clock.Since(TheEdgeShowsAt, () => world.Map.AddEffect(MapEffect.EdgeShows, MapEffect.Edge));
        SoapsUp(14.12f);
        DustBluster(24.30f);
        StandAt(30.0f, InTheMiddle);
        FreshPuff(31.67f, state.FirstPuffs);
        Suds(37.78f, AssSuds.Green);
        SqueakyClean(42.92f, state.FirstSweep);
        Suds(56.25f, AssSuds.Blue);
        SlipperySoap(0, AssSuds.Blue, bar: 61.38f, charge: 66.70f, duster: 70.31f);
        CarpetBeater(72.94f);
        SoapingSpree(82.08f);
        clock.Add(88.5f, Follow);
        TotalWash(93.25f);

        Suds(100.45f, state.TethersTail);
        FreshPuff(105.48f, state.TetheredPuffs);
        clock.Add(110.63f, PuffsPointTheirWay);
        PuffAndTumble(tethers: 112.66f, jumps: 119.2f);
        StandAt(113.6f, InTheMiddle);
        SoapingSpree(121.8f);
        Suds(128.8f, state.SecondSoap);
        SlipperySoap(1, state.SecondSoap, bar: 134.06f, charge: 139.46f, duster: 143.1f);
        clock.Add(146.0f, Follow);
        TotalWash(152.66f);

        FreshPuff(159.81f, state.Rows);
        EasternEwers(165.92f, brimOver: 171.05f, firstRinse: 176.10f);
        SoapingSpree(181.04f);
        Suds(190.18f, AssSuds.Blue);
        CarpetBeater(195.30f);
        SlipperySoap(2, AssSuds.Blue, bar: 202.43f, charge: 207.70f, duster: 211.3f);
        clock.Add(214.0f, Follow);
        Suds(220.97f, AssSuds.Green);
        SoapingSpree(225.95f);
        DustBluster(237.12f);
        StandAt(243.0f, InTheNorth);

        Suds(244.45f, AssSuds.Green);
        FreshPuff(249.59f, state.LastPuffs);
        SqueakyClean(255.70f, state.LastSweep);
        PuffAndTumble(tethers: 256.77f, jumps: 263.55f);
        SoapingSpree(269.0f);
        TotalWash(275.86f);
        CarryTheBleeding();
    }

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private Placement? SilkieNow => silkie is null ? null : new Placement(silkie.Position, silkie.Rotation);

    private void Follow()
    {
        follows = true;
        silkie?.SetTarget(Tank, follow: true, RunsAt);
        silkie?.KeepFacing(Tank);
    }

    // Keeps her target and her facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        silkie?.SetTarget(Tank, follow: false);
        silkie?.Follow(null);
        silkie?.StopMoving();
        silkie?.KeepFacing(null);
    }

    // UNVERIFIED: what she shows as she goes there.
    private void StandAt(float at, Placement there) => clock.Add(at, () =>
    {
        StandStill();
        silkie?.SetPosition(there);
    });

    private const float TailShowsAfter = 4.14f;

    private static readonly IReadOnlyDictionary<AssSuds, (uint Bar, ushort Tail, ushort Puff)> SudsIds = new Dictionary<AssSuds, (uint, ushort, ushort)>
    {
        [AssSuds.Green] = (ActionId.BracingSuds, StatusId.TailGreen, StatusId.PuffGreen),
        [AssSuds.Blue] = (ActionId.ChillingSuds, StatusId.TailBlue, StatusId.PuffBlue),
        [AssSuds.Yellow] = (ActionId.FizzlingSuds, StatusId.TailYellow, StatusId.PuffYellow),
    };

    private void Suds(float at, AssSuds colour)
    {
        clock.Add(at, () => silkie?.Cast(SudsIds[colour].Bar, animationLock: 1.1f));
        clock.Add(at + TailShowsAfter, () => Tail(colour));
    }

    private void Tail(AssSuds? colour)
    {
        if (state.Tail is { } before) silkie?.RemoveStatus(SudsIds[before].Tail);
        state.Tail = colour;
        if (colour is { } now) silkie?.AddStatus(SudsIds[now].Tail);
    }

    private const float BarredDustersGoOffAfter = 5.1f;

    private void SoapsUp(float at)
    {
        clock.Add(at, () =>
        {
            silkie?.Cast(ActionId.SoapsUp, animationLock: 1.1f);
            if (SilkieNow is { } here) Duster(AssSilkieActions.SoapsUpCone, AssSuds.Yellow, here);
        });
        clock.Add(at + BarredDustersGoOffAfter, () => Tail(null));
    }

    private void Duster(EnemyAction duster, AssSuds colour, Placement there)
    {
        foreach (var place in AssSilkieActions.Places(colour, there)) silkie?.CastFromHelper(duster, at: place);
    }

    private void DustBluster(float at) => clock.Add(at, () => silkie?.Cast(AssSilkieActions.DustBluster));

    private void TotalWash(float at) => clock.Add(at, () => silkie?.Cast(AssSilkieActions.TotalWash));

    // The bleed of the Total Wash before a later start, on the party for what is left of it.
    private void CarryTheBleeding()
    {
        var washed = new[] { 93.25f, 152.66f }.Select(at => at + BleedsAfter).Where(at => at < state.StartsAt).DefaultIfEmpty(float.NegativeInfinity).Max();
        var left = washed + AssSilkieActions.BleedingLasts - state.StartsAt;
        if (left <= 0f) return;
        foreach (var member in world.Party.ActiveMembers()) member.AddStatus(StatusId.Bleeding, left);
    }

    private const float BleedsAfter = 6.2f;

    // UNVERIFIED: when the puffs come.
    private const float PuffsComeAfter = 4.3f;
    private const float PuffsAreColouredAfter = 5.09f;

    private void FreshPuff(float at, IReadOnlyList<AssPuffComes> comes)
    {
        clock.Add(at, () => silkie?.Cast(ActionId.FreshPuff, animationLock: 1.1f));
        clock.Add(at + PuffsComeAfter, () =>
        {
            foreach (var left in state.Puffs) left.Enemy?.FadeOut();
            state.Puffs.Clear();
            foreach (var one in comes)
                state.Puffs.Add(new AssPuff(new Placement(one.Stands.OnTheFloor(), 0f), one.Colour, one.TetheredTo)
                {
                    Enemy = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Puff, NameId: BNpcNameId.Puff, Level: Level,
                        EnemyList: EnemyListMode.Never, Placement: new Placement(one.Stands.OnTheFloor(), 0f))),
                });
        });
        clock.Add(at + PuffsAreColouredAfter, () =>
        {
            foreach (var puff in state.Puffs)
                if (puff.Colour is { } colour) puff.Enemy?.AddStatus(SudsIds[colour].Puff);
        });
    }

    private void Colour(AssPuff puff, AssSuds? colour)
    {
        if (puff.Colour is { } before) puff.Enemy?.RemoveStatus(SudsIds[before].Puff);
        puff.Colour = colour;
        if (colour is { } now) puff.Enemy?.AddStatus(SudsIds[now].Puff);
    }

    // The quarter ahead of her twice, then five eighths of the floor, from that quarter on round the side it is named for.
    private void SqueakyClean(float at, AssSide side) => clock.Add(at, () =>
    {
        silkie?.Cast(side == AssSide.East ? ActionId.SqueakyCleanEast : ActionId.SqueakyCleanWest, animationLock: 1.1f);
        if (SilkieNow is not { } here) return;
        silkie?.CastFromHelper(AssSilkieActions.FirstSweep, at: here);
        silkie?.CastFromHelper(AssSilkieActions.SecondSweep, at: here);
        silkie?.CastFromHelper(side == AssSide.East ? AssSilkieActions.LastSweepEast : AssSilkieActions.LastSweepWest,
            at: here with { Rotation = here.Rotation + (side == AssSide.East ? -LastSweepTurns : LastSweepTurns) });
    });

    private const float LastSweepTurns = MathF.PI * 3f / 8f;

    // She lands where the marked player then stands, behind a green soap once it has thrown them. UNVERIFIED to a few tenths.
    private const float SheLandsAfterASoap = 1.6f;

    private void SlipperySoap(int soap, AssSuds colour, float bar, float charge, float duster)
    {
        SimCharacter? marked = null;
        SimCharacter? Marked() => marked.IsAlive() ? marked : marked = world.Party.FirstLiving(TheTankLast);
        clock.Add(bar, () =>
        {
            StandStill();
            marked = world.Party.Living(state.SoapsOn[soap]);
            if (Marked() is { } target) sign.Show(ActionId.SoapGoesAt, silkie, target);
            silkie?.Cast(ActionId.SlipperySoapBar, animationLock: 0.2f);
        });
        clock.Add(charge, () =>
        {
            if (Marked() is { } target) silkie?.Cast(AssSilkieActions.SlipperySoap[colour], target);
        });
        clock.Add(charge + SheLandsAfterASoap, () =>
        {
            if (Marked() is { } target) silkie?.SetPosition(target.Position);
        });
        clock.Add(duster, () =>
        {
            if (SilkieNow is { } here) Duster(AssSilkieActions.Soaped[colour], colour, here);
            Tail(null);
        });
    }

    private const float SheLandsAfterCarpetBeater = 0.9f;

    private void CarpetBeater(float at)
    {
        SimCharacter? beaten = null;
        clock.Add(at, () =>
        {
            beaten = Tank;
            if (beaten is null) return;
            beaten.AttachLockonVfx(LockonId.TankBuster);
            silkie?.Cast(AssSilkieActions.CarpetBeater, beaten);
        });
        clock.Add(at + 5f + SheLandsAfterCarpetBeater, () =>
        {
            StandStill();
            if (beaten is { } tank && tank.IsAlive()) silkie?.SetPosition(tank.Position);
        });
    }

    // UNVERIFIED: when a puff that went off leaves.
    private const float PuffsAreSpentAfter = 6.1f, PuffsLeaveAfter = 7.1f;

    // Whatever has a colour goes off at once, Silkie by her tail.
    private void SoapingSpree(float at) => clock.Add(at, () =>
    {
        silkie?.Cast(ActionId.SoapingSpree, animationLock: 1.1f);
        if (state.Tail is { } tail && SilkieNow is { } here) Duster(AssSilkieActions.Spree[tail], tail, here);
        var goOff = state.Puffs.Where(puff => puff.Colour is not null).ToList();
        foreach (var puff in goOff)
        {
            puff.Enemy?.Cast(ActionId.PuffsSoapingSpree, animationLock: 1.1f);
            Duster(AssSilkieActions.Spree[puff.Colour!.Value], puff.Colour.Value, puff.Stands);
        }
        world.Events.Add(PuffsAreSpentAfter, () =>
        {
            Tail(null);
            foreach (var puff in goOff) Colour(puff, null);
        });
        world.Events.Add(PuffsLeaveAfter, () =>
        {
            foreach (var puff in goOff)
            {
                puff.Enemy?.FadeOut();
                state.Puffs.Remove(puff);
            }
        });
    });

    private const float PuffsLandAfterTheirJump = 0.5f;
    private const float TheirBarEndsAfter = 1.6f;

    private void PuffsPointTheirWay()
    {
        foreach (var puff in state.Puffs) puff.Enemy?.AddStatus(StatusId.PuffArrow, statusParam: StatusParam.PuffArrow);
    }

    // Each puff jumps ten yalms at the player it is tethered to and faces the way it went.
    private void PuffAndTumble(float tethers, float jumps)
    {
        clock.Add(tethers, () =>
        {
            foreach (var puff in state.Puffs)
            {
                if (puff.TetheredTo is not { } role || world.Party.Living(role) is not { } member) continue;
                member.AttachLockonVfx(LockonId.PuffTether);
                world.Tether(puff.Enemy, member, TetherId.Puff, jumps - tethers);
            }
        });
        clock.Add(jumps, () =>
        {
            foreach (var puff in state.Puffs)
            {
                if (puff.TetheredTo is not { } role || world.Party.Get(role) is not { } member) continue;
                var lands = puff.Stands.Face(member.Position).MoveForward(Geometry.PuffsJumpFar);
                puff.Enemy?.Cast(ActionId.PuffJumps, lands.Position, animationLock: 1.1f);
                silkie?.CastFromHelper(AssSilkieActions.PuffLands, lands.Position, lands);
                world.Events.Add(PuffsLandAfterTheirJump, () =>
                {
                    puff.Stands = lands;
                    puff.Enemy?.SetPosition(lands);
                });
            }
        });
        clock.Add(jumps + TheirBarEndsAfter, () =>
        {
            var landed = state.Puffs.Where(puff => puff.TetheredTo is not null).ToList();
            foreach (var puff in landed)
                if (landed.Any(other => other != puff && other.Stands.Position.FlatDistance(puff.Stands.Position) < Geometry.PuffsApart))
                {
                    silkie?.CastFromHelper(AssSilkieActions.BuffetedPuffs, at: puff.Stands);
                    return;
                }
        });
    }

    private const int Rinses = 10;
    private const float RinsesEvery = 0.845f, RinsesApart = 5.1f;
    // UNVERIFIED: when the ewers come and leave.
    private const float EwersComeAfter = 4.3f, EwersPourAfter = 7.9f, EwersLeaveAfterTheLastRinse = 2f;

    // An ewer at the north end of every column but one brims over, then its water runs the whole way south.
    private void EasternEwers(float at, float brimOver, float firstRinse)
    {
        clock.Add(at, () => silkie?.Cast(ActionId.EasternEwers, animationLock: 1.1f));
        foreach (var column in Enum.GetValues<AssColumn>().Where(column => column != state.DryColumn))
        {
            var stands = new Placement(new Vector3(AssSilkieState.ColumnsAt[(int)column], 0f, -Geometry.EwersStandOut), 0f);
            SimEnemy? ewer = null;
            clock.Add(at + EwersComeAfter, () => ewer = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Ewer, NameId: BNpcNameId.Ewer, Level: Level,
                EnemyList: EnemyListMode.Never, Placement: stands)));
            clock.Add(brimOver, () => ewer?.Cast(AssSilkieActions.BrimOver));
            clock.Add(at + EwersPourAfter, () => ewer?.AddStatus(StatusId.EwerPours, statusParam: StatusParam.EwerPours));
            for (var rinse = 0; rinse < Rinses; rinse++)
            {
                var there = stands.MoveForward(MathF.Min(rinse * RinsesApart, 2f * Geometry.EwersStandOut));
                clock.Add(firstRinse + rinse * RinsesEvery, () => silkie?.CastFromHelper(AssSilkieActions.Rinse, at: there));
            }
            clock.Add(firstRinse + Rinses * RinsesEvery + EwersLeaveAfterTheLastRinse, () => ewer?.FadeOut());
        }
    }

    private const float BleedsOnOffTheEdgeFor = 15f;
    private const float TheEdgeShowsAt = 15.5f;

    // The purple border bleeds whoever stands on it, and for a while after.
    private void TheEdge()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var outside = clock.Now >= TheEdgeShowsAt && AssZone.SilkiesRoom.Arena.IsOutside(member.Position);
            if (outside == member.HasStatus(StatusId.BleedingOnTheEdge)) continue;
            if (outside)
            {
                member.RemoveStatus(StatusId.BleedingOffTheEdge);
                member.AddStatus(StatusId.BleedingOnTheEdge);
                mistakes.Tell([member], "bled on the purple border");
            }
            else
            {
                member.RemoveStatus(StatusId.BleedingOnTheEdge);
                member.AddStatus(StatusId.BleedingOffTheEdge, BleedsOnOffTheEdgeFor);
            }
        }
    }

    public void Tick(float delta, float elapsed)
    {
        // With her target down she turns on the next.
        if (silkie is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else silkie.SetTarget(Tank, follow: false);
        }
        swings.Tick();
        TheEdge();
        mistakes.Tick();
    }

    // A sweep and a soap give each puff they go over her colour, and the ewers' water takes any off it.
    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is ActionId.FirstSweep or ActionId.SecondSweep or ActionId.LastSweepEast or ActionId.LastSweepWest)
            Wash(resolved.NpcHits, state.Tail, CastSpec.ActionEffectOffset);
        if (resolved.Action.ActionId is ActionId.SlipperySoapBlue or ActionId.SlipperySoapGreen or ActionId.SlipperySoapYellow)
            Wash(resolved.NpcHits.Where(puff => RunOver(resolved, puff)), state.Tail);
        if (resolved.Action.ActionId == ActionId.Rinse) Wash(resolved.NpcHits, null);
    }

    // She stops at the marked player, who is the farthest of those she hits.
    private static bool RunOver(ActionResolved soap, SimEnemy puff)
        => soap.Hits.Count > 0
            && soap.Origin.Position.FlatDistance(puff.Position) <= soap.Hits.Max(hit => soap.Origin.Position.FlatDistance(hit.Position)) + puff.HitboxRadius;

    private void Wash(IEnumerable<SimEnemy> hit, AssSuds? colour, float after = 0f)
    {
        var washed = state.Puffs.Where(puff => puff.Enemy is { } enemy && hit.Contains(enemy) && puff.Colour != colour).ToList();
        if (washed.Count > 0)
            world.Events.Add(after, () =>
            {
                foreach (var puff in washed) Colour(puff, colour);
            });
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is { Reason: StatusLossReason.Expired, StatusId: StatusId.ForkedLightning, Holder: ISimPartyMember }) silkie?.CastFromHelper(AssSilkieActions.SoapsudStatic, lost.Holder);
    }
}
