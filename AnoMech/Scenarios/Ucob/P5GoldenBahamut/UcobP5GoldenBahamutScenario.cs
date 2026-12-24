using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob.P5Exaflares;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

// UCoB P5, Golden Bahamut, from 40 s after Teraflare, the party already raised by Phoenix with Phoenix's Blessing and a
// full limit break gauge, to the Morn Afah enrage. Teraflare and the raise aren't played: the sim can't raise a party
// member. No health is played, so he never falls; the enrage plays out without killing, and a run that reaches it is a
// clear. No enmity is played either: his target is the main tank's seat until a Provoke gives it to another.
//
// Five Morn Afahs, each a stack the whole party shares round a rolled seat, the third under a tank's limit break 3 when
// the party takes it so; four Akh Morns on his target, growing a hit each time, shared by both tanks, then one tank's
// alone under its invulnerability (the main tank's, then, after a Provoke, the off tank's), then shared again; and four
// Exaflare sets, upstream's drill's lanes (UcobP5ExaflaresState), each rolled on its own.
public sealed class UcobP5GoldenBahamutScenario : IScenario, IStartsFromAPart
{
    // Retail's: his first swing after the first Akh Morn, 16.4 s after he turns targetable, then one each 3.04 s he
    // isn't casting. UNVERIFIED: his reach.
    private const float FirstSwing = 21.35f;
    private const float AutoAttackEvery = 3.04f;
    private const float AutoAttackReachPastHisHitbox = 3.5f;

    // Retail's music: the phase's track (UcobZone.P5) plays from 8.55 s after Teraflare, his own from 43.61 s.
    private const ushort BgmHis = 499;
    private const float BgmHisAt = 3.61f;

    // A follow-up hit's time after the cast's own.
    public const float AkhMornSecondHitAfter = 2.1f;
    public const float AkhMornHitsApart = 1.07f;
    public const float EnrageSecondHitAfter = 2.2f;
    public const float EnrageHitsApart = 1.15f;
    // UNVERIFIED: every clear seen ended four follow-ups in.
    public const int EnrageFollowUps = 7;

    public string Name => "Golden Bahamut";
    public IPhase Phase => UcobZone.P5;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly UcobP5GoldenBahamutSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UcobP5GoldenBahamutLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private UcobP5GoldenBahamutState state = null!;
    private SimEnemy? bahamut;

    internal UcobP5GoldenBahamutState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP5GoldenBahamutState(world.Rng, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        SpawnBahamut();
        state.Bahamut = bahamut;
        if (state.StartsWith != UcobP5GoldenBahamutPart.Start) world.Events.Add(0f, PickUpMidPhase);
        else world.Events.Add(0f, () => new FightSoFar(world, UcobFightSoFar.ThroughTheRebirth).Show([bahamut]));
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobP5GoldenBahamutState>)AiStrats[idx]).Run(state, world);

        clock.Add(0f, ThePhoenixsBlessing);
        clock.Add(HeShowsAt, () => Warps.Play(world, bahamut, TimelineId.BahamutShows));
        clock.Add(4.95f, HeTurnsTargetableOnTheMainTank);
        clock.Add(5.04f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[0]));
        AkhMorn(13.17f, Actions.AkhMornShared, Actions.AkhMornSharedRest, hits: 3);
        Exaflares(state.Exaflares[0]);
        AkhMorn(44.64f, Actions.AkhMornAlone, Actions.AkhMornAloneRest, hits: 4);
        clock.Add(60.14f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[1]));
        Exaflares(state.Exaflares[1]);
        clock.Add(MornAfah3At, () => MornAfah(
            state.TankLimitBreak3ForMornAfah3 ? Actions.MornAfahUnderTankLimitBreak3 : Actions.MornAfah, state.MornAfahTargets[2]));
        AkhMorn(107.64f, Actions.AkhMornAlone, Actions.AkhMornAloneRest, hits: 5);
        Exaflares(state.Exaflares[2]);
        clock.Add(143.39f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[3]));
        AkhMorn(157.57f, Actions.AkhMornShared, Actions.AkhMornSharedRest, hits: 6);
        Exaflares(state.Exaflares[3]);
        clock.Add(194.00f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[4]));
        MornAfahEnrage(202.10f, state.MornAfahTargets[5]);

        for (var swing = FirstSwing; swing < 202f; swing += AutoAttackEvery) clock.Add(swing, SwingAtHisTarget);
    }

    private const float MornAfah3At = 93.48f;

    // The run starts 31.45 s into the track before his; a later start switches to his at once.
    public float BgmSecondsAtStart => 31.45f;

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var startsAt = UcobP5GoldenBahamutParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UcobP5GoldenBahamutParts.All));
        instanceWorld.Events.Add(MathF.Max(0f, BgmHisAt - startsAt), () => instanceWorld.SwitchBgm(BgmHis));
    }

    public void Tick(float delta, float elapsed)
    {
        if (bahamut is { Targetable: true } boss && boss.Target is { } target) boss.KeepFacing(target);
    }

    // From the start he arrives by his own show timeline; a later start finds him standing. UNVERIFIED: that he is
    // unseen before it.
    private const float HeShowsAt = 1.9f;

    private void SpawnBahamut()
    {
        bahamut = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BahamutPrime,
            NameId: BNpcNameId.BahamutPrime,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: state.StartsWith == UcobP5GoldenBahamutPart.Start ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f),
            LayoutId: BNpcLayoutId.BahamutPrime,
            Statuses: [new SpawnStatus(StatusId.LohsDaih, (ushort)LohsDaihTransformation)]));
        bahamut?.SetProvokable(true);
    }

    // He is up on the main tank, whom the strat's Provoke may yet move off him, with the blessing on everyone and the
    // gauge full, or empty once the third Morn Afah took the main tank's limit break 3.
    private void PickUpMidPhase()
    {
        ThePhoenixsBlessing();
        if (state.TankLimitBreak3ForMornAfah3 && clock.Now > MornAfah3At) world.Party.LimitBreak.Set(0f);
        HeTurnsTargetableOnTheMainTank();
    }

    // UNVERIFIED: that the blessing has no timer.
    private void ThePhoenixsBlessing()
    {
        world.Party.LimitBreak.Set(TankPresses.LimitBreak3Bars);
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
            member.AddStatus(StatusId.PhoenixsBlessing);
    }

    private void HeTurnsTargetableOnTheMainTank()
    {
        if (bahamut is not { } boss) return;
        boss.SetTargetable(true);
        if (world.Party.Get(PartyRole.MainTank) is { } mainTank) boss.SetTarget(mainTank, follow: false);
    }

    private void SwingAtHisTarget()
    {
        if (bahamut is not { Targetable: true } boss || !boss.IsAlive() || boss.AnimationLock) return;
        if (boss.Target is not { } target || !target.IsAlive()) return;
        if (FlatDistance(boss.Position, target.Position) > boss.HitboxRadius + target.HitboxRadius + AutoAttackReachPastHisHitbox) return;
        boss.Cast(Actions.AutoAttack, target);
    }

    private void MornAfah(EnemyAction action, PartyRole seat)
    {
        if (bahamut is { } boss && boss.IsAlive() && LivingOrNext(seat) is { } target) boss.Cast(action, target);
    }

    // Every hit at his target as it lands, the first his cast's own.
    private void AkhMorn(float castAt, EnemyAction cast, EnemyAction rest, int hits)
    {
        if (!clock.Plays(castAt)) return;
        clock.Add(castAt, () => AtHisTarget(cast));
        var firstHit = castAt + (Natives.Data.Action(cast.ActionId)?.CastSeconds ?? 0f);
        for (var hit = 1; hit < hits; hit++)
            clock.Add(firstHit + AkhMornSecondHitAfter + (hit - 1) * AkhMornHitsApart, () => AtHisTarget(rest));
    }

    private void AtHisTarget(EnemyAction action)
    {
        if (bahamut is not { } boss || !boss.IsAlive()) return;
        var target = boss.Target is { } aimed && aimed.IsAlive() ? aimed : LivingOrNext(PartyRole.MainTank);
        if (target is not null) boss.Cast(action, target);
    }

    // His cast, then the lanes' arrows and eruptions, each lane's first eruption its arrow's own release.
    private void Exaflares(UcobP5ExaflaresState set)
    {
        if (!clock.Plays(set.BossCast)) return;
        clock.Add(set.BossCast, () => bahamut?.Cast(Actions.Exaflare));
        foreach (var line in set.Lines)
        {
            clock.Add(line.TelegraphAt, () => bahamut?.CastFromHelper(Actions.ExaflareFirst, at: new Placement(line.Start, line.Rotation)));
            foreach (var hit in line.Hits.Skip(1))
                clock.Add(hit.Time, () => bahamut?.CastFromHelper(Actions.ExaflareRest, at: new Placement(hit.Position, line.Rotation)));
        }
    }

    private void MornAfahEnrage(float castAt, PartyRole seat)
    {
        clock.Add(castAt, () =>
        {
            if (bahamut is { } boss && boss.IsAlive() && LivingOrNext(seat) is { } target) boss.Cast(Actions.MornAfahEnrage, target);
        });
        var firstHit = castAt + (Natives.Data.Action(Actions.MornAfahEnrage.ActionId)?.CastSeconds ?? 0f);
        for (var hit = 1; hit <= EnrageFollowUps; hit++)
            clock.Add(firstHit + EnrageSecondHitAfter + (hit - 1) * EnrageHitsApart, () =>
            {
                if (bahamut is { } boss && boss.IsAlive() && LivingOrNext(seat) is { } target) boss.Cast(Actions.MornAfahEnrageRest, target);
            });
    }

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
