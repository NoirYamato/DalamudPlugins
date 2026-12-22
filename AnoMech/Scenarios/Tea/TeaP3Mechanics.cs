using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// Alexander Prime, Brute Justice and Cruise Chaser, and every attack of the phase from Temporal Stasis on, one per run.
// Each attack is scheduled from a time on the run's own clock, so a scenario's Run reads as the fight's timeline. No
// enmity and no health are played: his target changes only by a Provoke. Every P3 piece is made here and reaches the
// world, the presses, the helper casts and the clock through this.
public sealed partial class TeaP3AlexanderPrime
{
    private readonly SimWorld world;
    private readonly TeaPresses presses;

    public TeaP3AlexanderPrime(SimWorld world, TeaPresses presses)
    {
        this.world = world;
        this.presses = presses;
        Alexander = new TeaBoss(world, P3Rules.NoWalk);
        BruteJustice = new TeaBoss(world, P3Rules.NoWalk);
        CruiseChaser = new TeaBoss(world, P3Rules.NoWalk);
        presses.Provoked += provoke => Alexander.Hear(provoke, P3Duration.ProvokeTakesHold, () => Played);
        AlexandersCone = new TeaBossCone(world, Alexander);
        BruteJusticesCone = new TeaBossCone(world, BruteJustice);
        CruiseChasersCone = new TeaBossCone(world, CruiseChaser);
        Plaints = new TeaPlaints(world, presses, CastFromHelper, () => Played);
        Stasis = new TeaP3Stasis(this);
        Busters = new TeaP3Busters(this);
        AutoAttacks = new TeaP3AutoAttacks(this);
        Plasmaspheres = new TeaP3Plasmaspheres(this);
        TrueHeart = new TeaP3TrueHeart(this);
        Inception = new TeaP3Inception(this);
        Wormhole = new TeaP3Wormhole(this);
        DivineJudgment = new TeaP3DivineJudgment(this);
    }

    internal SimWorld World => world;

    internal TeaPresses Presses => presses;

    public TeaBoss Alexander { get; }
    public TeaBoss BruteJustice { get; }
    public TeaBoss CruiseChaser { get; }

    public TeaBossCone AlexandersCone { get; }
    public TeaBossCone BruteJusticesCone { get; }
    public TeaBossCone CruiseChasersCone { get; }

    public TeaPlaints Plaints { get; }

    public TeaP3Stasis Stasis { get; }

    public TeaP3Busters Busters { get; }

    public TeaP3AutoAttacks AutoAttacks { get; }

    public TeaP3Plasmaspheres Plasmaspheres { get; }

    public TeaP3TrueHeart TrueHeart { get; }

    public TeaP3Inception Inception { get; }

    public TeaP3Wormhole Wormhole { get; }

    public TeaP3DivineJudgment DivineJudgment { get; }

    // Inception's layout is written with him north of the middle (P3Geometry) and mirrored north to south when he stands
    // south; the scenario sets the side from the run's roll before anything is played.
    public bool HeStandsNorthForInception { get; set; } = true;

    public Vector3 OnHisSide(Vector3 withHimNorth) => HeStandsNorthForInception ? withHimNorth : withHimNorth with { Z = -withHimNorth.Z };

    // He has fallen, on the timeline, ending Divine Judgment's bar: nothing of his decides or hits from then on. What
    // follows his fall (the countdown, the last blow) is Divine Judgment's alone, and plays until the run's end.
    public bool Fallen { get; private set; }

    public void HeHasFallen() => Fallen = true;

    // The run's timeline has ended before he fell: nothing decides from then on either.
    public bool Over { get; private set; }

    public bool Played => !Fallen && !Over;

    // Called as the run starts, before the strat's Run. From the stasis he stands north, untargetable and off the enemy
    // list; a later start has him targetable in the middle, which the spawn's own config carries, since the client drops a
    // turn sent before it has the actor. The robots are spawned unseen, every part showing them. Listed by hand, each is on
    // the enemy list while it can be targeted.
    public void Spawn(bool fromTheStasis)
    {
        Alexander.Spawn(new EnemySpawnConfig(
            BNpcBaseId: P3ActorId.AlexanderPrimeBase,
            NameId: P3ActorId.AlexanderPrimeName,
            Level: TeaConstants.Level,
            Targetable: !fromTheStasis,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.Visible,
            Placement: fromTheStasis ? P3Geometry.AlexanderPrimeForTheStasis : P3Geometry.AlexanderPrimeInTheMiddle,
            LayoutId: P3ActorId.AlexanderPrimeLayout,
            ModelState: P3ActorId.AlexanderPrimeModelState));
        BruteJustice.Spawn(Robot(P3ActorId.BruteJusticeBase, P3ActorId.BruteJusticeName, P3ActorId.BruteJusticeLayout));
        CruiseChaser.Spawn(Robot(P3ActorId.CruiseChaserBase, P3ActorId.CruiseChaserName, P3ActorId.CruiseChaserLayout));
    }

    private static EnemySpawnConfig Robot(uint bnpcBaseId, uint nameId, uint layoutId) => new(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: TeaConstants.Level,
        Targetable: false,
        EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: P3Geometry.AlexanderPrimeInTheMiddle,
        LayoutId: layoutId);

    // What the True Heart's gift leaves on every living seat from Inception on, with no timer.
    public void EnigmaCodex()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
            member.AddStatus(TeaConstants.StatusId.EnigmaCodex);
    }

    // A later start's target, as the last Provoke before the part left him: no enmity is played.
    public void TakeTarget(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member) Alexander.SetTarget(member);
    }

    // `seat` while it lives, else the first living seat in seat order.
    public SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    // The helper takes his name, and stands on his spot unless `at` says otherwise.
    public void CastFromHelper(EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => Alexander.Enemy?.CastFromHelper(action, target, at, animationVariation);

    // A run pinned to end before the last part.
    public void EndsHere(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Over = true, file, line);

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        Alexander.Position();
        BruteJustice.Position();
        CruiseChaser.Position();
        Plasmaspheres.Tick();
        TrueHeart.Tick();
        DivineJudgment.Tick();
        if (!Played) return;
        Alexander.Tick();
        BruteJustice.Tick();
        CruiseChaser.Tick();
        AutoAttacks.Tick();
    }

    // For a boss's model, which shows a turn a flush late: on its spot, turned to `at`.
    public static void Turn(TeaBoss boss, Vector3 at)
    {
        if (boss.Enemy is not { } enemy || !enemy.IsAlive() || TeaParty.Apart(enemy.Position, at) < 0.01f) return;
        enemy.SetPosition(enemy.Placement().Face(at));
    }

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });

    private void CastOnHim(float at, EnemyAction action, string file, int line)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(action);
        }, file, line);
}

// Temporal Stasis's casts and the bosses' comings and goings around it.
public sealed partial class TeaP3AlexanderPrime
{
    // The track BJCC's fall leaves playing, from the run's start.
    public void BeforeTheStasis(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            world.SwitchBgm(P3Bgm.BeforeTheStasis);
            world.Map.AddEffect(P3MapEffect.BeforeTheStasisSlot7, P3MapEffect.BeforeTheStasisSlot);
            world.Map.AddEffect(P3MapEffect.BeforeTheStasisSlot2, P3MapEffect.StasisSlot2);
        }, file, line);

    // The fight speaks it 4.33 s ahead of Temporal Stasis's bar, before the run opens, so it comes as the run opens.
    public void HeAnnouncesHimself(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) world.Map.BattleTalk(P3ActorId.AlexanderPrimeName, P3BattleTalkId.IAmAlexanderTheCreator, 4000, Alexander.Enemy?.EntityId ?? 0u);
        }, file, line);

    // His bar, cast facing south from his spot north of the middle, which he keeps until he warps out.
    public void TemporalStasis(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            Alexander.KeepItsFacing();
            alexander.Cast(TeaP3Actions.TemporalStasis);
        }, file, line);

    // Brute Justice on one cardinal of west and east, Cruise Chaser on the other, each facing south as he does, untargetable
    // and off the enemy list.
    public void TheRobotsShow(float at, bool bruteJusticeWest, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            var west = new Placement(new Vector3(-P3Geometry.RobotsOutForTheStasis, 0f, 0f), P3Geometry.FacingSouth);
            var east = new Placement(new Vector3(P3Geometry.RobotsOutForTheStasis, 0f, 0f), P3Geometry.FacingSouth);
            BruteJustice.KeepItsFacing();
            CruiseChaser.KeepItsFacing();
            BruteJustice.WarpIn(bruteJusticeWest ? west : east, targetable: false);
            CruiseChaser.WarpIn(bruteJusticeWest ? east : west, targetable: false);
        }, file, line);

    // Both robots go once their cones are spent, and he leaves his spot north for the middle.
    public void TheRobotsLeave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            BruteJustice.WarpOut();
            CruiseChaser.WarpOut();
        }, file, line);

    public void WarpsOut(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (!Played) return;
            Alexander.KeepItsFacing();
            Alexander.TurnUntargetable();
        }, file, line);
        At(at + P3Duration.WarpAfterTargetability, () =>
        {
            if (Played) Alexander.WarpOut();
        }, file, line);
    }

    // Targetable in the middle, on `seat`, or on the target he kept when none is given, his warp-in's timeline played; his
    // first swing `firstSwingAfter` he turns targetable.
    public void WarpsIn(float at, float firstSwingAfter, PartyRole? seat = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            AutoAttacks.FirstSwingAfterTurningTargetable(firstSwingAfter);
            if (seat is { } given) TakeTarget(given);
            Alexander.WarpIn(P3Geometry.AlexanderPrimeInTheMiddle, targetable: true);
        }, file, line);

    // His swings end with it.
    public void InceptionFormation(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        CastOnHim(at, TeaP3Actions.InceptionFormation, file, line);
        At(at, AutoAttacks.Stop, file, line);
    }
}

// Inception's comings and goings. He leaves after his formation's bar and shows on the rim on his side, untargetable,
// Brute Justice west and Cruise Chaser east, Shanoa across from him, each facing the middle. His Inception's animation
// hides him: unseen, he takes his Sacrament spot, and shows there only if the True Heart turned gold and flew to it.
// Cruise Chaser leaves with Inception and shows again in the middle for his swords. Once Super Jump has landed he shows in
// the middle, targetable, on the target he kept, and the robots and Shanoa go.
public sealed partial class TeaP3AlexanderPrime
{
    public SimEnemy? Shanoa { get; private set; }

    // Where he stands for Sacrament, once he has taken it.
    public Vector3? SacramentFrom { get; private set; }

    public void InceptionLayout(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (!Played) return;
            var rim = OnHisSide(new Vector3(0f, 0f, -P3Geometry.InceptionRadius));
            Alexander.KeepItsFacing();
            Alexander.WarpIn(new Placement(rim, 0f).Face(Vector3.Zero), targetable: false);
        }, file, line);
        At(at + P3Duration.RobotsWarpInAfterHim, () =>
        {
            if (!Played) return;
            BruteJustice.KeepItsFacing();
            CruiseChaser.KeepItsFacing();
            BruteJustice.WarpIn(new Placement(new Vector3(-P3Geometry.InceptionRadius, 0f, 0f), MathF.PI / 2f), targetable: false);
            CruiseChaser.WarpIn(new Placement(new Vector3(P3Geometry.InceptionRadius, 0f, 0f), -MathF.PI / 2f), targetable: false);
        }, file, line);
    }

    public void ShanoaShows(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            var across = OnHisSide(new Vector3(0f, 0f, P3Geometry.InceptionRadius));
            Shanoa = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P3ActorId.ShanoaBase,
                NameId: P3ActorId.ShanoaName,
                Level: TeaConstants.Level,
                Targetable: false,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.Visible,
                Placement: new Placement(across, 0f).Face(Vector3.Zero)));
        }, file, line);

    public void UndyingAffection(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Shanoa is { IsActive: true } shanoa) shanoa.Cast(TeaP3Actions.UndyingAffection);
        }, file, line);

    public void ShanoaMeows(float at, uint yell, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Shanoa is { IsActive: true }) NpcYells.Say(yell, P3ActorId.ShanoaName, "Shanoa");
        }, file, line);

    public void CruiseChasersInception(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && CruiseChaser.Enemy is { } cruiseChaser && cruiseChaser.IsAlive()) cruiseChaser.Cast(TeaP3Actions.CruiseChasersInception);
        }, file, line);

    public void JudgmentCrystal(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP3Actions.JudgmentCrystal, file, line);

    public void InceptionsBar(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP3Actions.Inception, file, line);

    public void CruiseChaserLeaves(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) CruiseChaser.WarpOut();
        }, file, line);

    // Unseen, on `spot`, facing the middle.
    public void TakesHisSacramentSpot(float at, Vector3 spot, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            SacramentFrom = spot;
            Alexander.Stand(new Placement(spot, 0f).Face(Vector3.Zero));
        }, file, line);

    public void CruiseChaserShowsInTheMiddle(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) CruiseChaser.WarpIn(new Placement(Vector3.Zero, 0f), targetable: false);
        }, file, line);

    // Only the gold heart's flight gives his spot away. UNVERIFIED: that without it he shows only as Sacrament goes off.
    public void ShowsOnHisSacramentSpot(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && TrueHeart.Gold && Alexander.Enemy is { } alexander) Alexander.WarpIn(alexander.Placement(), targetable: false);
        }, file, line);

    public void LeavesHisSacramentSpot(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) Alexander.WarpOut();
        }, file, line);

    // Back in the middle, targetable, on the target he kept; Shanoa fades with it.
    public void ShowsAgainInTheMiddle(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        WarpsIn(at, P3Duration.FirstAutoAttackAfterInception, seat: null, file, line);
        At(at, () => Shanoa?.FadeOut(), file, line);
    }

    public void BruteJusticeGoes(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) BruteJustice.WarpOut();
        }, file, line);
}

// Wormhole's comings and goings, as upstream's Wormhole scenario plays them. He leaves after his formation's bar, still on
// the enemy list and on the target he kept, and shows south on the circle, untargetable, with the robots on the north
// intercardinals, listed and untargetable, both on the main tank. Cruise Chaser warps through his numbers and leaves the
// list with them; Brute Justice leaves as the Enumerations are marked. He shows again in the middle, targetable, on the
// target he kept, before they go off.
public sealed partial class TeaP3AlexanderPrime
{
    // His swings end with it.
    public void WormholeFormation(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        CastOnHim(at, TeaP3Actions.WormholeFormation, file, line);
        At(at, AutoAttacks.Stop, file, line);
    }

    public void LeavesForWormhole(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Alexander.Enemy is not { } alexander) return;
            Alexander.KeepItsFacing();
            alexander.SetTargetable(false);
            alexander.PlayActionTimeline(ActionTimelineId.WarpStart);
        }, file, line);

    public void WormholeLayout(float at, bool bruteJusticeNorthWest, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            var robotsOut = P3Geometry.RobotsOutForWormhole;
            var west = new Placement(new Vector3(-robotsOut, 0f, -robotsOut), MathF.PI / 4f);
            var east = new Placement(new Vector3(robotsOut, 0f, -robotsOut), -MathF.PI / 4f);
            Alexander.WarpIn(P3Geometry.AlexanderPrimeForWormhole, targetable: false);
            Alexander.KeepItsFacing();
            BruteJustice.KeepItsFacing();
            CruiseChaser.KeepItsFacing();
            BruteJustice.WarpIn(bruteJusticeNorthWest ? west : east, targetable: false);
            CruiseChaser.WarpIn(bruteJusticeNorthWest ? east : west, targetable: false);
            BruteJustice.Enemy?.SetVisibleInEnemyList(true);
            CruiseChaser.Enemy?.SetVisibleInEnemyList(true);
        }, file, line);

    public void TheRobotsTakeTheMainTank(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            BruteJustice.Enemy?.SetTarget(LivingOrNext(PartyRole.MainTank), follow: false);
            CruiseChaser.Enemy?.SetTarget(LivingOrNext(PartyRole.MainTank), follow: false);
        }, file, line);

    public void CruiseChasersLimitCut(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(CruiseChaser, at, TeaP3Actions.LimitCut, file, line);

    public void LinkUp(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(BruteJustice, at, TeaP3Actions.LinkUp, file, line);

    public void CruiseChaserReadiesHisNumbers(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) CruiseChaser.Enemy?.SetAnimationState(1, 1);
        }, file, line);

    public void VoidOfRepentance(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP3Actions.VoidOfRepentance, file, line);

    // Out of sight until he lands behind his first number, still listed.
    public void CruiseChaserWarpsAwayForHisNumbers(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) CruiseChaser.Enemy?.PlayActionTimeline(ActionTimelineId.WarpStart);
        }, file, line);

    public void BruteJusticesSuperJump(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(BruteJustice, at, TeaP3Actions.WormholeSuperJump, file, line);

    public void BruteJusticesApocalypticRay(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(BruteJustice, at, TeaP3Actions.ApocalypticRay, file, line);

    public void MissileCommand(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(BruteJustice, at, TeaP3Actions.MissileCommand, file, line);

    public void CruiseChaserLeavesTheList(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) CruiseChaser.Enemy?.SetVisibleInEnemyList(false);
        }, file, line);

    public void BruteJusticeLeavesAfterWormhole(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) BruteJustice.WarpOut();
        }, file, line);

    public void BruteJusticeDropsHisTarget(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) BruteJustice.Enemy?.SetTarget(null);
        }, file, line);

    // Out of sight already: his warp's start, ahead of his showing in the middle.
    // His warp's start alone, which hides him: he keeps his facing and swings no more, but stays targetable until a later
    // line turns him untargetable or brings him back.
    public void StartsAWarp(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            Alexander.KeepItsFacing();
            Alexander.Enemy?.PlayActionTimeline(ActionTimelineId.WarpStart);
        }, file, line);

    private void CastOn(TeaBoss boss, float at, EnemyAction action, string file, int line)
        => At(at, () =>
        {
            if (Played && boss.Enemy is { } enemy && enemy.IsAlive()) enemy.Cast(action);
        }, file, line);
}
