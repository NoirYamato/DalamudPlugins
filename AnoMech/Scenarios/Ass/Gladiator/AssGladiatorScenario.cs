using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.Gladiator.AssGladiatorConstants;

namespace AnoMech.Scenarios.Ass.Gladiator;

// The whole of the Gladiator of Sil'dih on the fight's clock, from the pull to his last Flash of Steel; the enrage after it
// is not played.
public sealed class AssGladiatorScenario : IScenario, IStartsFromAPart
{
    public string Name => "Gladiator of Sil'dih";
    public IPhase Phase => AssZone.Gladiator;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AssGladiatorParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AssGladiatorSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AssGladiatorPartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];
    private static readonly PartyRole[] TheHealerFirst = [PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MainTank];

    private const float RunsAt = 8f;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AssGladiatorState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private AssLineSign sign = null!;
    private SimEnemy? gladiator;
    private bool follows;

    internal AssGladiatorState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AssGladiatorState(world.Rng.Fork("ass-gladiator"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AssGladiatorActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => gladiator, AssGladiatorActions.Attack,
            firstSwingAfter: state.StartsWith == AssGladiatorPart.Pull ? FirstSwing : BossAutoAttacks.Every);

        gladiator = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Gladiator, NameId: BNpcNameId.Gladiator, Level: Level, Targetable: true,
            Placement: state.StartsWith == AssGladiatorPart.Pull ? new Placement(Geometry.WaitsForThePull, 0f) : InTheMiddle));
        state.Gladiator = gladiator;
        sign = new AssLineSign(world);
        sign.Come();
        if (selectedAi is { } strat) ((IScenarioAi<AssGladiatorState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, Follow);
        FlashesOfSteel();
        SpectersOfMight(0, bar: 19.94f, rush: 28.11f);
        SpectersOfMight(1, bar: 39.09f, rush: 47.26f);
        SculptorsPassion(62.25f);
        MightySmite();
        CurseOfTheFallen();
        ToTheMiddle(132.11f);
        clock.Add(134.35f, () => gladiator?.Cast(ActionId.HatefulVisage, animationLock: 1.1f));
        Visages(() => state.Hateful, appear: 138.0f, wrath: 139.47f, flames: 141.52f, firstLines: 147.85f, secondLines: 149.85f, remains: 148.12f);
        AccursedVisage();
        Visages(() => state.Accursed, appear: 173.1f, wrath: 174.54f, flames: 176.58f, firstLines: 182.91f, secondLines: 184.92f, remains: 183.19f);
        CurseOfTheMonument();
        SpectersOfMight(2, bar: 256.00f, rush: 264.15f);
        SpectersOfMight(3, bar: 275.15f, rush: 283.39f);
        SculptorsPassion(298.40f);
    }

    private const float FirstSwing = 3.7f;

    private static readonly Placement InTheMiddle = new(Vector3.Zero, MathF.PI);

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        gladiator?.SetTarget(Tank, follow: true, RunsAt);
        gladiator?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        gladiator?.SetTarget(Tank, follow: false);
        gladiator?.Follow(null);
        gladiator?.StopMoving();
        gladiator?.KeepFacing(null);
    }

    private const float LandsAfter = 0.5f;

    private void ToTheMiddle(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            gladiator?.Cast(ActionId.ToTheMiddle, Vector3.Zero, animationLock: 1.1f);
        });
        clock.Add(at + LandsAfter, () => gladiator?.SetPosition(InTheMiddle));
    }

    private void FlashesOfSteel()
    {
        foreach (var at in new[] { 6.80f, 116.90f, 157.25f, 192.34f, 240.83f, 314.80f }) clock.Add(at, () => gladiator?.Cast(AssGladiatorActions.FlashOfSteel));
    }

    // From the bar's start. UNVERIFIED: when the mirages come and go.
    private const float MiragesComeAfter = 5.0f;
    private const float MiragesLeaveAfterTheRush = 14.0f;
    private const float RushRunsAfter = 9.98f;

    private static readonly IReadOnlyDictionary<AssGlows, uint> Rushes = new Dictionary<AssGlows, uint>
    {
        [AssGlows.One] = ActionId.RushOfMightOneGlow,
        [AssGlows.Two] = ActionId.RushOfMightTwoGlows,
        [AssGlows.Three] = ActionId.RushOfMightThreeGlows,
    };

    // Two mirages run along the diagonals from two corners, farther with each glow, and each cleaves the half of the floor
    // ahead of where it stops, then the half behind.
    private void SpectersOfMight(int wave, float bar, float rush)
    {
        clock.Add(bar, () => gladiator?.Cast(ActionId.SpecterOfMight, animationLock: 1.1f));
        var side = AssGladiatorState.FromTheNorth(wave) ? -1f : 1f;
        Mirage(new Vector3(-Geometry.MiragesStandOut, 0f, side * Geometry.MiragesStandOut), state.Specters[wave].West, bar, rush);
        Mirage(new Vector3(Geometry.MiragesStandOut, 0f, side * Geometry.MiragesStandOut), state.Specters[wave].East, bar, rush);
    }

    private void Mirage(Vector3 corner, AssGlows glows, float bar, float rush)
    {
        var starts = new Placement(corner, 0f).Face(Vector3.Zero);
        var stops = starts with { Position = corner * (-AssGladiatorState.RunsPast(glows) / Geometry.MiragesStandOut) };
        SimEnemy? mirage = null;
        clock.Add(bar + MiragesComeAfter, () => mirage = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Mirage, NameId: BNpcNameId.Mirage,
            Level: Level, EnemyList: EnemyListMode.Never, Placement: starts)));
        clock.Add(rush, () =>
        {
            mirage?.Cast(Rushes[glows], corner, animationLock: 3.1f);
            gladiator?.CastFromHelper(AssGladiatorActions.RushOfMightAhead, at: stops);
            gladiator?.CastFromHelper(AssGladiatorActions.RushOfMightBehind, at: stops);
        });
        clock.Add(rush + RushRunsAfter + LandsAfter, () => mirage?.SetPosition(stops));
        clock.Add(rush + MiragesLeaveAfterTheRush, () => mirage?.FadeOut());
    }

    private void SculptorsPassion(float at)
    {
        SimCharacter? healer = null;
        clock.Add(at, () =>
        {
            healer = world.Party.FirstLiving(TheHealerFirst);
            StandStill();
            gladiator?.KeepFacing(healer);
            if (healer is not null) sign.Show(ActionId.PassionGoesAt, gladiator, healer);
        });
        clock.Add(at + 0.06f, () => gladiator?.Cast(ActionId.SculptorsPassionBar, animationLock: 0.2f));
        clock.Add(at + 5.32f, () =>
        {
            if ((healer.IsAlive() ? healer : world.Party.FirstLiving(TheHealerFirst)) is { } target) gladiator?.Cast(AssGladiatorActions.SculptorsPassion, target);
        });
        clock.Add(at + 7.5f, Follow);
    }

    private void MightySmite() => clock.Add(77.77f, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.TankBuster);
        gladiator?.Cast(AssGladiatorActions.MightySmite, tank);
    });

    private const float CursesShowAt = 96.99f, FirstCurseGoesOffAt = 110.99f, SecondCurseGoesOffAt = 113.99f;
    private const int LingeringHits = 5;
    private const float LingersEvery = 1.07f;

    private void CurseOfTheFallen()
    {
        clock.Add(90.92f, () => gladiator?.Cast(ActionId.CurseOfTheFallen, animationLock: 1.1f));
        var spreadsAt = state.SpreadsFirst ? FirstCurseGoesOffAt : SecondCurseGoesOffAt;
        var othersAt = state.SpreadsFirst ? SecondCurseGoesOffAt : FirstCurseGoesOffAt;
        clock.Add(CursesShowAt, () =>
        {
            foreach (var member in world.Party.ActiveMembers())
            {
                member.AddStatus(StatusId.EchoOfTheFallen, spreadsAt - CursesShowAt);
                if (CurseOf(member) == AssCurse.Stack) member.AddStatus(StatusId.ThunderousEcho, othersAt - CursesShowAt);
                if (CurseOf(member) == AssCurse.Puddle) member.AddStatus(StatusId.LingeringEchoes, othersAt - CursesShowAt);
            }
        });
        ToTheMiddle(98.04f);
        clock.Add(100.75f, () =>
        {
            gladiator?.Cast(AssGladiatorActions.RingsOut[state.Ring]);
            gladiator?.CastFromHelper(ActionId.RingOfMightSign, at: InTheMiddle);
            gladiator?.CastFromHelper(AssGladiatorActions.RingsIn[state.Ring], at: InTheMiddle);
        });
        clock.Add(spreadsAt, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) gladiator?.CastFromHelper(AssGladiatorActions.EchoOfTheFallen, member);
        });
        clock.Add(othersAt, () =>
        {
            foreach (var member in world.Party.ActiveMembers().ToList())
            {
                if (CurseOf(member) == AssCurse.Stack) gladiator?.CastFromHelper(AssGladiatorActions.ThunderousEcho, member);
                if (CurseOf(member) == AssCurse.Puddle) Linger(member.Position);
            }
        });
        clock.Add(112.9f, Follow);
    }

    private AssCurse? CurseOf(SimCharacter member) => member is ISimPartyMember { Role: var role } ? state.Curses[role] : null;

    private void Linger(Vector3 there)
    {
        for (var hit = 0; hit < LingeringHits; hit++)
            world.Events.Add(hit * LingersEvery, () => gladiator?.CastFromHelper(AssGladiatorActions.LingeringEchoes, there, new Placement(there, 0f)));
    }

    // UNVERIFIED: when the Regrets come, and when they and the Visages leave.
    private const float RegretsComeAfterTheWrath = 4.0f;
    private const float RegretsLeaveAfterTheirLine = 5.5f;
    private const float VisagesLeaveAfterTheirFlame = 11.5f;

    private static readonly float[] FirstLines = [-17.5f, -7.5f, 2.5f, 12.5f];
    private static readonly float[] SecondLines = [-12.5f, -2.5f, 7.5f, 17.5f];

    // Eight heads burn gold and silver over rows and columns while Regrets at the walls run lines across, four from the north
    // and four from the west, then four from the south and four from the east.
    private void Visages(Func<AssVisages> visages, float appear, float wrath, float flames, float firstLines, float secondLines, float remains)
    {
        foreach (var head in visages().Heads)
        {
            SimEnemy? visage = null;
            clock.Add(appear, () => visage = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Visage, NameId: BNpcNameId.Visage, Level: Level,
                EnemyList: EnemyListMode.Never, Placement: new Placement(head.Stands.OnTheFloor(), head.Rotation))));
            clock.Add(flames, () => visage?.Cast(head.Flame == AssFlame.Gold ? AssGladiatorActions.GoldenFlame : AssGladiatorActions.SilverFlame));
            clock.Add(flames + VisagesLeaveAfterTheirFlame, () => visage?.FadeOut());
        }
        clock.Add(wrath, () => gladiator?.Cast(ActionId.WrathOfRuin, animationLock: 1.1f));
        foreach (var along in FirstLines)
        {
            Regret(new Vector3(along, 0f, -Geometry.RegretsStandOut), 0f, wrath, firstLines);
            Regret(new Vector3(-Geometry.RegretsStandOut, 0f, along), MathF.PI / 2f, wrath, firstLines);
        }
        foreach (var along in SecondLines)
        {
            Regret(new Vector3(along, 0f, Geometry.RegretsStandOut), MathF.PI, wrath, secondLines);
            Regret(new Vector3(Geometry.RegretsStandOut, 0f, along), -MathF.PI / 2f, wrath, secondLines);
        }
        clock.Add(remains, () =>
        {
            gladiator?.Cast(ActionId.NothingBesideRemainsBar, animationLock: 1.1f);
            foreach (var member in world.Party.ActiveMembers())
            {
                member.AttachLockonVfx(LockonId.Spread);
                gladiator?.CastFromHelper(AssGladiatorActions.NothingBesideRemains, member);
            }
        });
    }

    private void Regret(Vector3 wall, float facing, float wrath, float line)
    {
        SimEnemy? regret = null;
        clock.Add(wrath + RegretsComeAfterTheWrath, () => regret = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Regret, NameId: BNpcNameId.Regret,
            Level: Level, EnemyList: EnemyListMode.Never, Placement: new Placement(wall, facing))));
        clock.Add(line, () => regret?.Cast(AssGladiatorActions.RackAndRuin, wall));
        clock.Add(line + RegretsLeaveAfterTheirLine, () => regret?.FadeOut());
    }

    private const float FatesShowAt = 173.50f, FatesLast = 17f;

    private void AccursedVisage()
    {
        clock.Add(169.41f, () => gladiator?.Cast(ActionId.AccursedVisage, animationLock: 1.1f));
        clock.Add(FatesShowAt, () =>
        {
            foreach (var member in world.Party.ActiveMembers())
            {
                var fate = state.Fates[((ISimPartyMember)member).Role];
                if (fate != AssFate.SilveredTwice) member.AddStatus(StatusId.GildedFate, FatesLast, fate == AssFate.GildedTwice ? (ushort)2 : (ushort)1);
                if (fate != AssFate.GildedTwice) member.AddStatus(StatusId.SilveredFate, FatesLast, fate == AssFate.SilveredTwice ? (ushort)2 : (ushort)1);
            }
        });
    }

    private const float ChainsShowAt = 214.68f, ChainsLast = 30f;
    private const float LinesShowAt = 214.81f, FirstScreamAt = 233.87f, SecondScreamAt = 237.87f;
    private const float ScreamRunsOutBefore = 0.06f;

    private static readonly (PartyRole, PartyRole)[] Chained =
        [(PartyRole.MainTank, PartyRole.RegenHealer), (PartyRole.MeleeDpsA, PartyRole.PhysRangedDps)];

    private static readonly float[] CirclePairsAt = [215.53f, 216.11f, 216.73f, 217.31f];

    private void CurseOfTheMonument()
    {
        ToTheMiddle(207.54f);
        clock.Add(209.70f, () =>
        {
            gladiator?.Cast(ActionId.CurseOfTheMonument, animationLock: 1.1f);
            foreach (var member in world.Party.ActiveMembers()) member.AttachLockonVfx(LockonId.Monument);
        });
        clock.Add(ChainsShowAt, () =>
        {
            foreach (var (one, other) in Chained)
                if (world.Party.Living(one) is { } a && world.Party.Living(other) is { } b)
                    world.Tether(a, b, TetherId.Chains, ChainsLast, StatusId.ChainsOfResentment).BreaksWhen(chain => chain.StretchGt(Geometry.ChainsBreakPast));
        });
        clock.Add(LinesShowAt, () =>
        {
            foreach (var member in world.Party.ActiveMembers())
            {
                var first = state.Lines[((ISimPartyMember)member).Role] == AssLine.First;
                var lasts = (first ? FirstScreamAt : SecondScreamAt) - ScreamRunsOutBefore - LinesShowAt;
                member.AddStatus(first ? StatusId.FirstInLine : StatusId.SecondInLine, lasts);
                member.AddStatus(StatusId.ScreamOfTheFallen, lasts);
            }
        });
        clock.Add(214.90f, () => Sunders(Vector3.Zero));
        for (var pair = 0; pair < CirclePairsAt.Length; pair++)
        {
            var bearing = (state.FirstCircles == AssAxis.NorthSouth ? 0 : 2) + pair;
            clock.Add(CirclePairsAt[pair], () =>
            {
                Sunders(CircleAt(bearing));
                Sunders(-CircleAt(bearing));
            });
        }
        clock.Add(215.5f, Follow);
        ToTheMiddle(225.87f);
        clock.Add(228.21f, () => gladiator?.Cast(ActionId.ColossalWreck, animationLock: 1.1f));
        clock.Add(228.21f, () => Towers(state.FirstTowers));
        clock.Add(232.23f, () => Towers(state.FirstTowers == AssAxis.NorthSouth ? AssAxis.EastWest : AssAxis.NorthSouth));
        clock.Add(FirstScreamAt, () => Scream(AssLine.First));
        clock.Add(SecondScreamAt, () => Scream(AssLine.Second));
        clock.Add(240.5f, Follow);
    }

    private void Sunders(Vector3 there) => gladiator?.CastFromHelper(AssGladiatorActions.SunderedRemains, at: new Placement(there, 0f));

    // The circles stand on a square's corners and the middles of its sides, an eighth of the way round apart.
    private static Vector3 CircleAt(int eighth)
    {
        var bearing = eighth * MathF.PI / 4f;
        return new Vector3(MathF.Round(MathF.Sin(bearing)), 0f, -MathF.Round(MathF.Cos(bearing))) * Geometry.CirclesStandOut;
    }

    private void Towers(AssAxis axis)
    {
        var there = axis == AssAxis.NorthSouth ? new Vector3(0f, 0f, Geometry.TowersStandOut) : new Vector3(Geometry.TowersStandOut, 0f, 0f);
        gladiator?.CastFromHelper(AssGladiatorActions.Explosion, at: new Placement(there, 0f));
        gladiator?.CastFromHelper(AssGladiatorActions.Explosion, at: new Placement(-there, 0f));
    }

    private void Scream(AssLine line)
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
            if (state.Lines[((ISimPartyMember)member).Role] == line) gladiator?.CastFromHelper(AssGladiatorActions.ScreamOfTheFallen, member);
    }

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (gladiator is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else gladiator.SetTarget(Tank, follow: false);
        }
        swings.Tick();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
        => Core.Game.Towers.ResolveTower(world, resolved, ActionId.Explosion, AssGladiatorActions.MassiveExplosion, minSoakers: 1);

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    // A Fate kills as it runs out, and only the other colour's flame lifts it.
    public void OnStatusLost(StatusLost lost)
    {
        if (lost is { Reason: StatusLossReason.Expired, StatusId: StatusId.GildedFate }) lost.Holder.DieOfStatus(lost.StatusId, "a silver flame lifts it");
        if (lost is { Reason: StatusLossReason.Expired, StatusId: StatusId.SilveredFate }) lost.Holder.DieOfStatus(lost.StatusId, "a golden flame lifts it");
    }

    // A chain left on hits both it binds as it runs out.
    public void OnTetherEnded(TetherEnded ended)
    {
        if (ended.Reason != TetherEndReason.Expired || ended.Tether.TetherId != TetherId.Chains) return;
        foreach (var held in new[] { ended.Tether.A, ended.Tether.B })
            if (held is not null) gladiator?.CastFromHelper(AssGladiatorActions.ChainsOfResentment, held);
    }
}
