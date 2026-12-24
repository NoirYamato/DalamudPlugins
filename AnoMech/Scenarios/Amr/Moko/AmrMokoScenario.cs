using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

// The whole of Moko on the fight's clock, from the pull to the last Kenki Release before his enrage.
public sealed class AmrMokoScenario : IScenario, IStartsFromAPart
{
    public string Name => "Moko the Restless";
    public IPhase Phase => AmrZone.Moko;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmrMokoParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmrMokoSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmrMokoEuPartyFinderAi(), new AmrMokoNaPartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float FirstSwing = 4.2f;
    private const float BarsHoldHim = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -8f), 0f);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, AmrMokoPlaces.North);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmrMokoState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private SimEnemy? moko;
    private bool follows;

    internal AmrMokoState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmrMokoState(world.Rng.Fork("amr-moko"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmrMokoActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => moko, AmrMokoActions.Attack,
            firstSwingAfter: state.StartsWith == AmrMokoPart.Pull ? FirstSwing : BossAutoAttacks.Every);

        moko = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Moko, NameId: BNpcNameId.Moko, Level: Level, Targetable: true,
            Placement: state.StartsWith == AmrMokoPart.Pull ? WaitsForThePull : InTheMiddle,
            Statuses: [new SpawnStatus(StatusId.Swords, StatusParam.SwordsAtRest)]));
        state.Moko = moko;
        if (selectedAi is { } strat) ((IScenarioAi<AmrMokoState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, Follow);
        KenkiRelease(11.40f);
        world.Events.Add(MathF.Max(0f, 16.70f - state.StartsAt), () => world.Map.AddEffect(MapEffect.FloorChanges, MapEffect.Floor));
        clock.Add(23.55f, () =>
        {
            StandStill();
            HoldHisSwings(until: 66.2f);
        });
        TripleKasumiGiri(state.Triples[0], bar: 23.60f, blades: [23.60f, 27.11f, 30.64f], second: 37.69f, third: 40.74f);
        TripleKasumiGiri(state.Triples[1], bar: 43.92f, blades: [43.92f, 47.44f, 50.97f], second: 57.98f, third: 61.06f);
        Sheathe(state.Triples[1], 64.20f, 64.96f);
        LateralSlice(66.31f);
        clock.Add(71.65f, Follow);

        WarpToTheMiddle(77.78f, 78.80f);
        Auspice(AmrMokoActions.ScarletAuspice, StatusParam.SwordsOrange, 79.10f);
        Bar(87.23f, ActionId.BoundlessScarletBar);
        clock.Add(87.28f, () => state.Explosions.SelectMany(pair => pair).ToList().ForEach(line => CastAlong(AmrMokoActions.BoundlessScarlet, line)));
        clock.Add(90.28f, () => Paint(MapEffect.FirstOrangeLine, Enum.GetValues<AmrLine>(), MapEffect.Comes));
        Swords(91.62f, StatusParam.SwordsAtRest);
        InvocationOfVengeance(bar: 93.77f, debuffs: 97.59f, first: 112.65f, second: 120.68f);
        clock.Add(99.6f, () => HoldHisSwings(until: 113.5f));
        FleetingIaiGiri(99.91f, jump: 109.13f);
        Explosions(state.Explosions[0], 100.52f);
        Explosions(state.Explosions[1], 107.54f);
        clock.Add(113.9f, Follow);
        KenkiRelease(123.65f);

        WarpToTheMiddle(135.86f, 136.89f);
        Bar(137.06f, ActionId.ShadowTwin);
        clock.Add(143.21f, () => moko?.Cast(AmrMokoActions.MoonlessNight));
        Shadows(state.Twins[0].Shadows, come: 140.93f, iai: 143.38f, secondBlades: 149.36f, jump: 155.57f);
        clock.Add(149.28f, () => moko?.SetTargetable(false));
        Edge(state.Twins[0].Edge, bar: 149.38f, falls: 155.45f);
        Clearout(state.Twins[0].Claws, come: 147.22f, bar: 149.50f, second: 158.11f, last: 160.17f, leave: 163.2f);
        clock.Add(163.87f, () => moko?.Cast(AmrMokoActions.MoonlessNight));
        Shadows(state.Twins[1].Shadows, come: 161.68f, iai: 164.18f, secondBlades: 170.15f, jump: 176.40f);
        Edge(state.Twins[1].Edge, bar: 170.02f, falls: 176.09f);
        Clearout(state.Twins[1].Claws, come: 167.88f, bar: 170.15f, second: 178.75f, last: 180.80f, leave: 183.8f);
        clock.Add(184.10f, () =>
        {
            moko?.SetTargetable(true);
            swings.SwingAsSoonAsHeCan();
        });
        KenkiRelease(184.19f);
        clock.Add(192.7f, Follow);

        WarpToTheMiddle(197.44f, 198.46f);
        Auspice(AmrMokoActions.AzureAuspice, StatusParam.SwordsBlue, 198.64f);
        Bar(206.76f, ActionId.BoundlessAzureBar);
        clock.Add(206.85f, () => state.Upwells.ToList().ForEach(line => CastAlong(AmrMokoActions.BoundlessAzure, line)));
        clock.Add(209.83f, () => Paint(MapEffect.FirstBlueLine, Enum.GetValues<AmrLine>(), MapEffect.Comes));
        Swords(211.20f, StatusParam.SwordsAtRest);
        clock.Add(213.5f, Follow);
        Upwell(state.Upwells[0], 213.90f);
        Upwell(state.Upwells[1], 216.92f);
        Upwell(state.Upwells[2], 219.89f);
        Upwell(state.Upwells[3], 222.93f);
        WarpToTheMiddle(227.34f, 228.37f);
        clock.Add(228.5f, () => HoldHisSwings(until: 256.94f));
        TripleKasumiGiri(state.Triples[2], bar: 228.59f, blades: [228.59f, 232.11f, 235.63f], second: 242.66f, third: 245.75f);
        KenkiRelease(248.89f);
        Sheathe(state.Triples[2], 257.03f, 257.78f);
        clock.Add(259.25f, Follow);

        WarpToTheMiddle(262.22f, 263.25f);
        Bar(263.43f, ActionId.SoldiersOfDeath);
        Archers(come: 267.3f, coloured: 268.24f, first: 273.41f, second: 293.56f, leave: 297.65f);
        Bar(269.58f, ActionId.ShadowTwin);
        Shadows(state.Soldiers, come: 273.41f, iai: 275.85f, secondBlades: 281.82f, jump: 288.03f);
        clock.Add(275.65f, Follow);
        WarpToTheMiddle(294.72f, 295.74f);
        clock.Add(294.75f, () => HoldHisSwings(until: float.PositiveInfinity));
        TripleKasumiGiri(state.Triples[3], bar: 296.05f, blades: [296.05f, 299.58f, 303.10f], second: 310.13f, third: 313.25f);
        KenkiRelease(316.40f);
        Sheathe(state.Triples[3], 324.54f, 325.30f);
        LateralSlice(326.64f);
        KenkiRelease(334.95f);
    }

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        moko?.SetTarget(Tank, follow: true, RunsAt);
        moko?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        moko?.SetTarget(Tank, follow: false);
        moko?.Follow(null);
        moko?.StopMoving();
        moko?.KeepFacing(null);
    }

    private void HoldHisSwings(float until) => swings.HoldUntil(clock.RunTime(until));

    private void Bar(float at, uint actionId, float holdsHim = BarsHoldHim) => clock.Add(at, () => moko?.Cast(actionId, animationLock: holdsHim));

    private void KenkiRelease(float at) => clock.Add(at, () => moko?.Cast(AmrMokoActions.KenkiRelease));

    private void WarpToTheMiddle(float at, float swordsBack)
    {
        clock.Add(at, () =>
        {
            StandStill();
            Swords(null);
            moko?.Cast(ActionId.WarpToTheMiddle, InTheMiddle.Position);
        });
        clock.Add(at + LandsAfterAJump, () => moko?.SetPosition(InTheMiddle));
        Swords(swordsBack, StatusParam.SwordsAtRest);
    }

    private void LateralSlice(float at) => clock.Add(at, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.TankBuster);
        moko?.Cast(AmrMokoActions.LateralSlice, tank);
    });

    // -- His swords --

    private void Swords(float at, ushort form) => clock.Add(at, () => Swords(form));

    private void Swords(ushort? form)
    {
        moko?.RemoveStatus(StatusId.Swords);
        if (form is { } shown) moko?.AddStatus(StatusId.Swords, statusParam: shown);
    }

    private const float SwordsLightUpAfter = 4.96f, SwordsGoOutAfter = 8.13f;

    private void Auspice(EnemyAction auspice, ushort form, float at)
    {
        clock.Add(at, () =>
        {
            Swords(null);
            moko?.Cast(auspice);
        });
        clock.Add(at + SwordsLightUpAfter, () => Swords(form));
        clock.Add(at + SwordsGoOutAfter, () => Swords(null));
    }

    private void Sheathe(IReadOnlyList<AmrCut> triple, float at, float atRest)
    {
        clock.Add(at, () => moko?.Cast(triple[^1].Form == AmrForm.Orange ? ActionId.SheathesAfterOrange : ActionId.SheathesAfterBlue));
        Swords(atRest, StatusParam.SwordsAtRest);
    }

    // -- Triple Kasumi-giri --

    private const float TheFirstCutTakes = 12f, ALaterCutTakes = 1f;
    private const float HisBladesShowFor = 3f;
    private const float RoundHisFeetAfter = 0.09f;
    private const float SwordsShowTheCutFor = 2.05f;

    private const float TurnsAfterACut = 0.4f;

    private void TripleKasumiGiri(IReadOnlyList<AmrCut> cuts, float bar, float[] blades, float second, float third)
    {
        for (var i = 0; i < cuts.Count; i++)
        {
            var cut = cuts[i];
            clock.Add(blades[i], () => Blade(moko, StatusParamOf(cut), HisBladesShowFor));
        }
        clock.Add(bar, () => Swords(null));
        Cut(bar, AmrMokoActions.FirstCuts[cuts[0]], cuts[0], TheFirstCutTakes);
        Cut(second, AmrMokoActions.LaterCuts[cuts[1]], cuts[1], ALaterCutTakes);
        Cut(third, AmrMokoActions.LaterCuts[cuts[2]], cuts[2], ALaterCutTakes);
        for (var i = 0; i < cuts.Count - 1; i++) clock.Add((i == 0 ? bar + TheFirstCutTakes : second + ALaterCutTakes) + SwordsShowTheCutFor, () => Swords(null));
    }

    private void Cut(float at, EnemyAction action, AmrCut cut, float takes)
    {
        clock.Add(at, () => moko?.Cast(action));
        clock.Add(at + takes, () => Swords(cut.Form == AmrForm.Orange ? StatusParam.SwordsOrange : StatusParam.SwordsBlue));
        clock.Add(at + takes + RoundHisFeetAfter, () => moko?.CastFromHelper(AmrMokoActions.RoundHisFeet[cut.Form]));
        clock.Add(at + takes + TurnsAfterACut, () =>
        {
            if (moko is { } he) he.SetRotation(he.Rotation + cut.Blade.Turn());
        });
    }

    private const ushort FirstBladeOfATriple = 588, FirstBladeOfHisOthers = 584, FormsApart = 4;

    private static ushort StatusParamOf(AmrCut cut) => (ushort)(FirstBladeOfATriple + (int)cut.Form * FormsApart + (int)cut.Blade);

    private static ushort StatusParamOf(AmrBlade blade) => (ushort)(FirstBladeOfHisOthers + (int)blade);

    private static void Blade(SimEnemy? one, ushort param, float lasts) => one?.AddStatus(StatusId.Giri, lasts, param);

    // -- Scarlet --

    private void CastAlong(EnemyAction action, AmrLine line) => moko?.CastFromHelper(action, at: line.Along());

    private void Paint(byte firstLine, IEnumerable<AmrLine> lines, uint beat)
    {
        foreach (var line in lines) world.Map.AddEffect(beat, (byte)(firstLine + (int)line));
    }

    private void Explosions(IReadOnlyList<AmrLine> pair, float at) => clock.Add(at, () =>
    {
        Paint(MapEffect.FirstOrangeLine, pair, MapEffect.Glows);
        foreach (var line in pair) CastAlong(AmrMokoActions.Explosion, line);
    });

    private void InvocationOfVengeance(float bar, float debuffs, float first, float second)
    {
        Bar(bar, ActionId.InvocationOfVengeance, holdsHim: 0.1f);
        var (flames, pyres) = state.FirstDebuff == AmrDebuff.Flame ? (first, second) : (second, first);
        clock.Add(debuffs, () =>
        {
            foreach (var role in world.Party.Seats.Roles)
            {
                if (world.Party.Living(role) is not { } member) continue;
                member.AddStatus(StatusId.VengefulFlame, flames - debuffs);
                if (state.Pyres.Contains(role)) member.AddStatus(StatusId.VengefulPyre, pyres - debuffs);
            }
        });
        clock.Add(flames, () => GoOffOn(AmrMokoActions.VengefulFlame, world.Party.Seats.Roles));
        clock.Add(pyres, () => GoOffOn(AmrMokoActions.VengefulPyre, state.Pyres));
    }

    private void GoOffOn(EnemyAction action, IReadOnlyList<PartyRole> roles)
    {
        foreach (var role in roles)
            if (world.Party.Living(role) is { } member) moko?.CastFromHelper(action, member);
    }

    // -- Fleeting Iai-giri --

    // UNVERIFIED for the shadows.
    private const float LandsAfterAJump = 0.6f;
    // A jumper lands facing the way it jumped and turns to its player's facing before it cuts, and a set of shadows cuts together
    // once the last of them has turned.
    private const float CutsAfterAJump = 1.11f, LaterForEachDegree = 0.0041f;
    private const float FleetingsBladeShowsFor = 10f;

    private void FleetingIaiGiri(float bar, float jump)
    {
        SimCharacter? tethered = null;
        clock.Add(bar, () =>
        {
            tethered = world.Party.Living(state.FleetingAt) ?? Tank;
            Swords(null);
            Blade(moko, StatusParamOf(state.FleetingBlade), FleetingsBladeShowsFor);
            Tether(moko, tethered, jump - bar - 0.2f);
            moko?.Cast(ActionId.Fleeting, animationLock: 0.1f);
        });
        clock.Add(jump, () =>
        {
            var cut = FirstCutAfter(jump, JumpBehind(moko, tethered, ActionId.FleetingJump, Geometry.HeLandsBehind));
            clock.Add(cut, () => moko?.Cast(AmrMokoActions.FleetingCuts[state.FleetingBlade]));
            Swords(cut + 1.3f, StatusParam.SwordsAtRest);
        });
    }

    private float FirstCutAfter(float jump, float degreesToTurn)
    {
        var cut = jump + CutsAfterAJump + degreesToTurn * LaterForEachDegree;
        state.FirstCutLandsAt = cut + AmrMokoActions.TwinsFirstCut.ResolvesAfter();
        return cut;
    }

    private void Tether(SimEnemy? from, SimCharacter? to, float lasts)
    {
        if (to is null) return;
        world.Tether(from, to, TetherId.RatAndMouse, lasts);
        to.AddStatus(StatusId.RatAndMouse, lasts);
    }

    // How many degrees it has to turn once it lands.
    private float JumpBehind(SimEnemy? one, SimCharacter? player, uint jump, float behind)
    {
        if (one is null || player is null) return 0f;
        var lands = player.Placement().MoveForward(-behind);
        var way = lands.Position - one.Position;
        one.Cast(jump, lands.Position, animationLock: 0.1f);
        world.Events.Add(LandsAfterAJump, () => one.SetPosition(lands));
        return MathF.Abs(MathF.IEEERemainder(lands.Rotation - MathF.Atan2(way.X, way.Z), MathF.Tau)) * 180f / MathF.PI;
    }

    // -- Shadow-twin --

    private const float ShadowsBladesShowFor = 5f;
    private const float ASecondCutComesAfter = 3.12f;
    private const float ShadowsLeaveAfter = 2.05f, TouchingOnesReleaseAfter = 2.1f;

    private SimEnemy? SpawnProp(uint baseId, uint nameId, Placement stands, params SpawnStatus[] statuses) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: baseId, NameId: nameId, Level: Level, EnemyList: EnemyListMode.Never, Placement: stands, Statuses: statuses));

    private void Shadows(IReadOnlyList<AmrTwin> twins, float come, float iai, float secondBlades, float jump)
    {
        var shadows = new List<(SimEnemy? Shadow, AmrTwin Twin)>();
        clock.Add(come, () =>
        {
            state.Shadows.Clear();
            foreach (var twin in twins)
            {
                var shadow = SpawnProp(BNpcBaseId.Shadow, BNpcNameId.Shadow, new Placement(twin.Stands.OnTheFloor(), AmrMokoPlaces.North),
                    new SpawnStatus(StatusId.Swords, StatusParam.ShadowsSwords));
                shadows.Add((shadow, twin));
                if (shadow is not null) state.Shadows[twin.On] = shadow;
            }
        });
        clock.Add(iai, () =>
        {
            foreach (var (shadow, twin) in shadows)
            {
                Blade(shadow, StatusParamOf(AmrBlade.Front), ShadowsBladesShowFor);
                Tether(shadow, world.Party.Living(twin.On), jump - iai - 0.2f);
                shadow?.Cast(ActionId.TwinsDoubleIai, animationLock: 0.1f);
            }
        });
        clock.Add(secondBlades, () => shadows.ForEach(one => Blade(one.Shadow, StatusParamOf(one.Twin.SecondBlade), ShadowsBladesShowFor)));
        clock.Add(jump, () =>
        {
            var turns = shadows.Select(one => JumpBehind(one.Shadow, world.Party.Living(one.Twin.On), ActionId.TwinsJump, Geometry.AShadowLandsBehind)).ToList();
            TheirCuts(shadows, FirstCutAfter(jump, turns.Max()));
        });
    }

    private void TheirCuts(IReadOnlyList<(SimEnemy? Shadow, AmrTwin Twin)> shadows, float firstCut)
    {
        HashSet<SimEnemy> touching = [];
        clock.Add(firstCut, () =>
        {
            for (var i = 0; i < shadows.Count; i++)
            for (var j = i + 1; j < shadows.Count; j++)
            {
                if (shadows[i].Shadow is not { } one || shadows[j].Shadow is not { } other) continue;
                if (one.Position.FlatDistance(other.Position) >= Geometry.ShadowsTouchWithin) continue;
                world.Tether(one, other, TetherId.ShadowsTouch);
                touching.UnionWith([one, other]);
            }
            foreach (var (shadow, _) in shadows) shadow?.Cast(AmrMokoActions.TwinsFirstCut);
        });
        clock.Add(firstCut + ASecondCutComesAfter, () =>
        {
            foreach (var (shadow, twin) in shadows) shadow?.Cast(AmrMokoActions.TwinsSecondCuts[twin.SecondBlade]);
        });
        var done = firstCut + ASecondCutComesAfter + AmrMokoActions.TwinsFirstCut.ReleasesAfter();
        clock.Add(done + ShadowsLeaveAfter, () =>
        {
            foreach (var (shadow, _) in shadows)
                if (shadow is not null && !touching.Contains(shadow)) shadow.FadeOut();
        });
        clock.Add(done + TouchingOnesReleaseAfter, () =>
        {
            foreach (var shadow in touching) shadow.Cast(AmrMokoActions.TouchingShadowsRelease);
        });
    }

    private const int Baits = 2;
    private const float KatanasStayFor = 2f;

    private void Edge(AmrEdge edge, float bar, float falls)
    {
        var katanas = new List<SimEnemy?>();
        clock.Add(bar, () =>
        {
            moko?.AddStatus(StatusId.Shows, statusParam: edge == AmrEdge.Near ? StatusParam.NearEdge : StatusParam.FarEdge);
            moko?.Cast(edge == AmrEdge.Near ? ActionId.NearEdge : ActionId.FarEdge, animationLock: BarsHoldHim);
            // UNVERIFIED: what they show before they fall.
            for (var i = 0; i < Baits; i++)
                katanas.Add(world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Katana, NameId: BNpcNameId.Katana, Level: Level,
                    EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, Placement: InTheMiddle)));
        });
        clock.Add(falls, () =>
        {
            moko?.RemoveStatus(StatusId.Shows);
            var nearestFirst = world.Party.ActiveMembers().Where(member => member.IsAlive()).OrderBy(member => member.Position.Flat().Length()).ToList();
            var baits = (edge == AmrEdge.Near ? nearestFirst.Take(Baits) : nearestFirst.TakeLast(Baits)).ToList();
            foreach (var (bait, katana) in baits.Zip(katanas))
            {
                katana?.SetPosition(bait.Position);
                katana?.Cast(AmrMokoActions.AccursedEdge);
            }
        });
        clock.Add(falls + KatanasStayFor, () => katanas.ForEach(katana => katana?.FadeOut()));
    }

    // UNVERIFIED: when the claws, the shadows and the archers come, to a few tenths.
    private void Clearout(AmrClaws at, float come, float bar, float second, float last, float leave)
    {
        const float west = MathF.PI / 2f, north = 0f;
        var first = new Placement(at == AmrClaws.EastAndWest ? new Vector3(-Geometry.ClawsStandOut, 0f, 0f) : new Vector3(0f, 0f, -Geometry.ClawsStandOut),
            at == AmrClaws.EastAndWest ? west : north);
        var claws = new List<SimEnemy?>();
        clock.Add(come, () => claws.AddRange(new[] { first, new Placement(-first.Position, first.Rotation + MathF.PI) }
            .Select(stands => SpawnProp(BNpcBaseId.Claw, BNpcNameId.Claw, stands, new SpawnStatus(StatusId.Shows, StatusParam.Claw)))));
        Sweep(bar, AmrMokoActions.Clearout);
        Sweep(second, AmrMokoActions.SecondClearout);
        Sweep(last, AmrMokoActions.LastClearout);
        clock.Add(leave, () => claws.ForEach(claw => claw?.FadeOut()));

        void Sweep(float when, EnemyAction clearout) => clock.Add(when, () => claws.ForEach(claw => claw?.Cast(clearout)));
    }

    // -- Azure --

    private const float AnUpwellTakes = 7f;
    private const int WavesALine = 5;
    private static readonly float[] ItsWavesAfter = [1.43f, 3.47f, 5.48f, 7.49f, 9.49f];

    private void Upwell(AmrLine line, float at)
    {
        clock.Add(at, () =>
        {
            Paint(MapEffect.FirstBlueLine, [line], MapEffect.Glows);
            CastAlong(AmrMokoActions.Upwell, line);
        });
        for (var wave = 1; wave <= WavesALine; wave++)
        {
            var outward = wave * Geometry.WaveIsWide;
            clock.Add(at + AnUpwellTakes + ItsWavesAfter[wave - 1], () =>
            {
                Roll(line.Along().MoveRight(outward));
                Roll(line.Along().AddToRotation(MathF.PI).MoveRight(outward));
            });
        }

        void Roll(Placement from)
        {
            if (MathF.Max(MathF.Abs(from.Position.X), MathF.Abs(from.Position.Z)) < Geometry.WallsStandOut - 0.1f) moko?.CastFromHelper(AmrMokoActions.UpwellsWave, at: from);
        }
    }

    // -- Soldiers of Death --

    private void Archers(float come, float coloured, float first, float second, float leave)
    {
        var archers = new List<(SimEnemy? Archer, AmrArcher Shot)>();
        clock.Add(come, () => archers.AddRange(state.Archers.Select(one => (SpawnProp(BNpcBaseId.Archer, BNpcNameId.Archer,
            new Placement(one.Stands.OnTheFloor(), 0f).Face(MathF.Abs(one.Stands.X) > MathF.Abs(one.Stands.Y) ? new Vector3(0f, 0f, one.Stands.Y) : new Vector3(one.Stands.X, 0f, 0f))), one))));
        clock.Add(coloured, () => archers.ForEach(one => one.Archer?.AddStatus(StatusId.Shows,
            statusParam: one.Shot.Form == AmrForm.Orange ? StatusParam.ArcherOfRain : StatusParam.ArcherOfStorm)));
        Shoot(first, AmrMokoActions.FirstShots);
        Shoot(second, AmrMokoActions.SecondShots);
        clock.Add(leave, () => archers.ForEach(one => one.Archer?.FadeOut()));

        void Shoot(float when, IReadOnlyDictionary<AmrForm, EnemyAction> shots) => clock.Add(when, () =>
            archers.ForEach(one => one.Archer?.Cast(shots[one.Shot.Form], one.Shot.Shoots.OnTheFloor())));
    }

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (moko is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else moko.SetTarget(Tank, follow: false);
        }
        swings.Tick();
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
}
