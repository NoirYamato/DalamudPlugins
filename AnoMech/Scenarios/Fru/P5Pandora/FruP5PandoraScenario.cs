using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5Constants;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// Pandora, from her turning targetable to her fall: three cycles of Fulgent Blade and Akh Morn, the first two with
// Paradise Regained and Polarizing Strikes, Pandora's Box between them, and Paradise Lost to close. Fulgent Blade,
// Paradise Regained and Polarizing Strikes play upstream's scenarios' events and rules on the phase's clock, each cycle
// rolled anew; the rest, and her swings, on a clock whose 0 is her turning targetable.
// Her own swing hits no one: a helper's lands on each tank 0.71 s later. Pandora's Box kills whoever a tank's limit
// break 3 doesn't cover as it lands; Paradise Lost's first bar fills the gauge as it ends, and she falls once a melee
// limit break 3 lands on her, before the enrage under it does.
public sealed partial class FruP5PandoraScenario : IScenario, IStartsFromAPart
{
    public string Name => "Pandora";
    public IPhase Phase => FruZone.P5;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly FruP5PandoraSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP5PandoraLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart => FruP5PandoraParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP5PandoraParts.All));

    // She swings at these moments and no other.
    public static readonly float[] SwingsAt =
    [
        3.06f, 14.34f, 17.50f, 20.65f, 23.80f, 26.96f, 41.25f, 66.07f, 69.23f, 93.88f, 97.04f,
        127.52f, 130.68f, 133.84f, 136.99f, 140.15f, 154.45f, 157.61f, 205.88f,
        218.16f, 221.30f, 224.45f, 227.61f, 230.77f, 245.07f, 248.23f,
    ];
    public const float SwingLandsAfter = 0.71f;
    public const float PandorasBoxAt = 100.20f;
    public const float PandorasBoxLands = 114.51f;
    public const float ParadiseLostAt = 250.41f;
    // Her bar ends at 262.35; the gauge is full 0.49 s later.
    public const float GaugeFills = 262.89f;
    public const float ParadiseLostLands = 271.91f;
    // A melee limit break 3's damage lands with its animation, after its effect. UNVERIFIED for Pandora: UWU's Lahabrea.
    public const float MeleeLimitBreakLandsAfter = 2.27f;
    // The gauge creeps by 220 units every 3 s outside the fight's own refill: a full gauge's worth in 409 s.
    public const float GaugeFullAfter = 409f;
    // UNVERIFIED: full. The fight's gauge as Pandora turns targetable is the party's doing, two bars or more, and full
    // before Pandora's Box either way.
    public const float GaugeAtThePull = 3f;
    // The tank's limit break 3 goes on the D of "Pandora's Box", 7.5 s into its bar.
    public const float TankPressAt = 107.70f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private FruP5PandoraState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<FruP5PandoraState>? ai;
    private SimEnemy? pandora;
    private TopP6LimitBreaks? limitBreaks;
    private bool fallen;

    internal FruP5PandoraState? State => state;
    internal TopP6LimitBreaks? LimitBreaks => limitBreaks;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new FruP5PandoraState(world.Rng, settingsWindow.Overrides, FruLpdu.LimitBreakTank(party));
        pandora = null;
        fallen = false;
        ResetFulgentBlade();
        ResetParadiseRegained();
        clock = new PhaseClock(world.Events, state.StartsAt);
        limitBreaks?.Dispose();
        limitBreaks = new TopP6LimitBreaks(world);
        limitBreaks.Resolved += OnLimitBreak;
        state.LimitBreaks = limitBreaks;
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<FruP5PandoraState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        world.Events.Add(0f, SpawnPandora);
        if (state.StartsWith == FruP5PandoraPart.Pull) world.Events.Add(0f, () => new FightSoFar(world, FruFightSoFar.ThroughTheOracle).Show([pandora]));
        world.Events.Add(0f, FillTheGaugeAsTheRunStarts);
        foreach (var at in SwingsAt)
        {
            clock.Add(at, Swing);
            clock.Add(at + SwingLandsAfter, SwingLands);
        }
        for (var cycle = 0; cycle < Cycles; cycle++)
        {
            FulgentBlade(cycle);
            if (cycle < Cycles - 1)
            {
                ParadiseRegained(cycle);
                PolarizingStrikes(cycle);
            }
        }
        clock.Add(PandorasBoxAt, () => pandora?.Cast(FruP5Actions.PandorasBox));
        clock.Add(PandorasBoxLands, PandorasBoxLandsOnTheParty);
        clock.Add(ParadiseLostAt, () => pandora?.Cast(FruP5Actions.ParadiseLost));
        clock.Add(GaugeFills, () => limitBreaks?.SetGauge(TopP6LimitBreaks.Bars));
        clock.Add(ParadiseLostLands, ParadiseLostLandsOnTheParty);
        Lines();
    }

    public void Tick(float delta, float elapsed)
    {
        limitBreaks?.Tick();
        TickParadiseRegained();
        ai?.Tick(state, world, delta);
    }

    public void OnActionResolved(ActionResolved resolved) => ResolveTowers(resolved);

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    // She stands in the middle on the main tank, facing it, targetable from the pull.
    private void SpawnPandora()
    {
        pandora = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Pandora,
            NameId: BNpcNameId.Pandora,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.PandoraP5));
        pandora?.SetTarget(Living(PartyRole.MainTank), follow: false);
        pandora?.KeepFacing(Living(PartyRole.MainTank));
        state.Pandora = pandora;
    }

    // Full at the pull and through Pandora's Box, then creeping back from the tank's limit break 3:
    // a later start finds what that creep has given by then.
    private void FillTheGaugeAsTheRunStarts()
    {
        if (limitBreaks is null) return;
        var startsAt = state.StartsAt;
        limitBreaks.Rebuild(clock.RunTime(0f), clock.RunTime(GaugeFullAfter));
        limitBreaks.SetGauge(startsAt < TankPressAt
            ? GaugeAtThePull
            : TopP6LimitBreaks.RebuiltBars(startsAt, TankPressAt, TankPressAt + GaugeFullAfter));
    }

    private void Swing() => pandora?.Cast(ActionId.PandoraAttack, animationLock: 0.2f);

    // The hitting helper stands on Pandora, facing her way.
    private void SwingLands()
    {
        foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
            if (Living(tank) is { } target) pandora?.CastFromHelper(Actions.PandoraAutoAttack, target);
    }

    private void PandorasBoxLandsOnTheParty()
    {
        if (limitBreaks is null) return;
        limitBreaks.CatchUp();
        var verdicts = new Verdicts();
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
            switch (limitBreaks.TankLimitBreak3Cover(member))
            {
                case TopP6TankCover.TooLate:
                    verdicts.Kill(member, P5ActionId.PandorasBox, "the tank limit break 3 must be up at least 1 s before Pandora's Box lands");
                    break;
                case TopP6TankCover.Missing:
                    verdicts.Kill(member, P5ActionId.PandorasBox, "a tank limit break 3 must be up as Pandora's Box lands: press it on the D of "
                        + "\"Pandora's Box\" on her bar" + (limitBreaks.StarvedOfGauge ? TopP6LimitBreaks.GaugeWasShort : ""));
                    break;
            }
        verdicts.Deal();
    }

    private void OnLimitBreak(TopP6LimitBreakPress press)
    {
        if (fallen || clock.Now < ParadiseLostAt || pandora is not { } boss) return;
        if (!press.Is(TopP6LimitBreakKind.Melee) || press.TargetId != (ulong)boss.GameObjectId) return;
        fallen = true;
        world.Events.Add(MeleeLimitBreakLandsAfter, () => pandora?.Defeat(3f));
    }

    private void ParadiseLostLandsOnTheParty()
    {
        if (pandora is not { } boss || boss.Dead) return;
        limitBreaks?.CatchUp();
        var verdicts = new Verdicts();
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
            verdicts.Kill(member, P5ActionId.ParadiseLostEnrage, "Pandora still stood: a melee limit break 3 must land on her as soon as Paradise "
                + "Lost's first bar fills the gauge" + (limitBreaks?.StarvedOfGauge == true ? TopP6LimitBreaks.GaugeWasShort : ""));
        verdicts.Deal();
    }
}
