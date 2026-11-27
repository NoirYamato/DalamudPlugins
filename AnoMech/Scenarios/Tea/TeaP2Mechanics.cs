using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP2Boss { BruteJustice, CruiseChaser }

// Brute Justice and Cruise Chaser, and the attacks the phase plays. Each is scheduled from a time on the run's own
// clock, so a scenario's Run reads as the fight's timeline:
//
//     fight.Photon(start + 2.0f, Tanks);
//     fight.DoubleRocketPunch(start + 9.0f);
//
// and what follows a cast is scheduled from that cast's own event. No health is played: Photon is harmless and both
// bosses fall on the timeline. Each boss faces the one target the scenario gives it and walks after it once it is out
// of reach. A mistake kills by the fight's own rule, with the reason. Every helper cast goes through CastFromHelper,
// onto the zone's helper pool.
public sealed class TeaP2BruteJusticeAndCruiseChaser
{
    internal const string NonTankInThePunch =
        "Stood in Double Rocket Punch as a non-tank: it is a tank buster on Brute Justice's target, shared by everyone within 3 y of it";
    internal const string PunchTakenAlone =
        "Took Double Rocket Punch alone: it is shared by everyone within 3 y of Brute Justice's target, and needs both tanks in it";
    internal const string PunchWithoutMitigation =
        "Took Double Rocket Punch without enough mitigation: each tank's share needs a tank's cooldown";
    internal const string StoodWhereHeLanded =
        "Stood within 10 y of where Brute Justice landed: Super Jump lands on the player farthest from him and throws everyone else near it";

    private readonly SimWorld world;
    private readonly TeaPresses presses;

    public TeaP2BruteJusticeAndCruiseChaser(SimWorld world, TeaPresses presses)
    {
        var walk = new TeaBossWalk(P2Rules.BossWalkSpeed, P2Rules.BossStopsPastTheHitboxes, P2Rules.BossSetsOffPastTheHitboxes);
        BruteJustice = new TeaBoss(world, walk);
        CruiseChaser = new TeaBoss(world, walk);
        this.world = world;
        this.presses = presses;
        presses.Provoked += Hear;
    }

    public TeaBoss BruteJustice { get; }
    public TeaBoss CruiseChaser { get; }

    public TeaBoss this[TeaP2Boss boss] => boss == TeaP2Boss.BruteJustice ? BruteJustice : CruiseChaser;

    // Both bosses have fallen: nothing decides, walks or hits from then on.
    public bool Fallen { get; private set; }

    private bool Played => !Fallen;

    // Called as the run starts, never from an event: a strat's Run may stand them elsewhere at once, and a cast on an
    // actor spawned in its own frame plays no animation. Listed by hand: unseen, each stays hidden, untargetable and
    // off the enemy list until the fight shows it.
    public void Spawn(Placement bruteJustice, Placement cruiseChaser, bool unseen = false)
    {
        BruteJustice.Spawn(Boss(P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, TeaConstants.BNpcLayoutId.BruteJustice, bruteJustice, unseen));
        CruiseChaser.Spawn(Boss(P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, TeaConstants.BNpcLayoutId.CruiseChaser, cruiseChaser, unseen));
    }

    private static EnemySpawnConfig Boss(uint bnpcBaseId, uint nameId, uint layoutId, Placement placement, bool unseen) => new(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: Level,
        Targetable: !unseen,
        EnemyList: EnemyListMode.Manual,
        Visibility: unseen ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
        Placement: placement,
        LayoutId: layoutId);

    // Where a later start has `boss`, from a strat's Run.
    public void Stand(TeaP2Boss boss, Placement at) => this[boss].Stand(at);

    // No enmity is played: Brute Justice on the main tank's seat and Cruise Chaser on the off tank's.
    public void TakeTargets()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } mainTank) BruteJustice.SetTarget(mainTank);
        if (world.Party.Get(PartyRole.OffTank) is { } offTank) CruiseChaser.SetTarget(offTank);
    }

    // A Provoke on either boss gives it to whoever pressed it, P2Duration.ProvokeTakesHold after the press.
    private void Hear(TeaProvoke provoke)
    {
        BruteJustice.Hear(provoke, P2Duration.ProvokeTakesHold, () => Played);
        CruiseChaser.Hear(provoke, P2Duration.ProvokeTakesHold, () => Played);
    }

    // The helper takes the name of the boss whose attack it is, and stands on his spot unless `at` says otherwise.
    public void CastFromHelper(TeaP2Boss by, EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => this[by].Enemy?.CastFromHelper(action, target, at, animationVariation);

    // -- Photon --
    // Cruise Chaser's bar, then a hit from a helper on each living seat of `seats`, P2Duration.PhotonHitsAfterItsBar
    // after it goes out; he holds still for P2Duration.CruiseChaserHolds after it. It hurts nobody. UNVERIFIED: that
    // Photon 2's "tanks" are the two tank seats, not whoever holds the bosses.
    public void Photon(float castAt, IReadOnlyList<PartyRole> seats, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            cruiseChaser.Cast(Actions.Photon);
            world.Events.Add(Actions.Photon.ReleasesAfter() + P2Duration.PhotonHitsAfterItsBar, () =>
            {
                if (!Played || CruiseChaser.Enemy is not { } from) return;
                foreach (var member in seats.Select(seat => world.Party.Get(seat)).Where(member => member.IsAlive()).ToList())
                    CastFromHelper(TeaP2Boss.CruiseChaser, Actions.PhotonHit, member, from.Placement());
            }, file, line);
        }, file, line);

    // -- Double Rocket Punch --
    // Brute Justice's tank buster at his target, shared by everyone within the sheet's 3 y of where that target stands
    // as the bar ends. Each there dies of the first rule it breaks: a non-tank seat; fewer than
    // P2Rules.DoubleRocketPunchNeeds in it; a human tank on a tank's job short of P2Rules.DoubleRocketPunchMitigation. A
    // tank's invulnerability takes it through all three. With its target dead by then it decides nothing: its hit still
    // shows round where that target fell, and kills nobody. UNVERIFIED: that a non-tank in it dies, and that it kills
    // nobody once its target has died.
    public void DoubleRocketPunch(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice is not { Enemy: { } bruteJustice, Target: { } target } || !bruteJustice.IsAlive() || !target.IsAlive()) return;
            bruteJustice.Cast(Actions.DoubleRocketPunch, target);
            world.Events.Add(Actions.DoubleRocketPunch.ResolvesAfter(), () => ThePunchLandsOn(target), file, line);
        }, file, line);

    private void ThePunchLandsOn(SimCharacter target)
    {
        presses.CatchUp();
        if (!Played || !target.IsAlive()) return;
        var reach = SheetRange(P2ActionId.DoubleRocketPunch);
        var inIt = world.Party.ActiveMembers().Where(member => TeaParty.Apart(member.Position, target.Position) <= reach).ToList();
        var verdicts = new Verdicts();
        foreach (var member in inIt.Where(member => !TeaParty.Invulnerable(member)))
        {
            var why = !TeaParty.OnATankSeat(member) ? NonTankInThePunch
                : inIt.Count < P2Rules.DoubleRocketPunchNeeds ? PunchTakenAlone
                : ShortOfMitigation(member) ? PunchWithoutMitigation
                : null;
            if (why is not null) verdicts.Kill(member, P2ActionId.DoubleRocketPunch, why);
        }
        verdicts.Deal();
    }

    // As an EnemyAction's MinMit checks it: the human's alone, only while Mitigation.Required, and the shields it
    // counts are spent. A tank seat's human on another job has none of a tank's cooldowns and passes, as a bot does.
    private bool ShortOfMitigation(SimCharacter tank)
        => TeaParty.OnATankJob(tank) && DamageCheck.LethalCause(tank, VulnSpec.None, Severity.TankBuster.MinMit(P2Rules.DoubleRocketPunchMitigation),
            DamageKinds.FromAttackType(Natives.Data.Action(P2ActionId.DoubleRocketPunch)?.AttackType ?? 0), world.Party) is not null;

    // -- Super Jump --
    // The player Brute Justice picked as the bar ended, or the one he landed on if that one died first.
    public SimCharacter? SuperJumpsTarget { get; private set; }

    public Vector3? BruteJusticeLandedOn { get; private set; }

    // From its bar on he keeps his spot and facing whatever his tank does, until both fall. As the bar ends he picks the
    // player farthest from him, and P2Duration.SuperJumpLandsAfterItsBar after it goes out he lands where that player
    // stands then, or where the farthest living one does: everyone else within the sheet's 10 y of it dies, a tank under
    // its invulnerability too. The death stands in for the fight's throw, by a distance nobody gives: an invulnerability
    // stops no throw, and an anti-knockback, which does stop it, saves nobody here either. UNVERIFIED: when the pick is
    // read, that he lands where the player stands as he lands, and that the others near it die.
    public void SuperJump(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            BruteJustice.KeepItsFacing();
            bruteJustice.Cast(Actions.SuperJump);
            var landsAfter = Actions.SuperJump.ReleasesAfter() + P2Duration.SuperJumpLandsAfterItsBar;
            world.Events.Add(Actions.SuperJump.ResolvesAfter(), () =>
            {
                if (Played) SuperJumpsTarget = world.Party.Find.Farest(BruteJustice.Position());
            }, file, line);
            world.Events.Add(landsAfter - P2Duration.BruteJusticeTurnsAhead, () =>
            {
                if (Played) TurnBruteJusticeTo(WhomHeLandsOn()?.Position);
            }, file, line);
            world.Events.Add(landsAfter, Land, file, line);
        }, file, line);

    private SimCharacter? WhomHeLandsOn()
        => SuperJumpsTarget is { } picked && picked.IsAlive() ? picked : world.Party.Find.Farest(BruteJustice.Position());

    // Cast from where he still stands, so the client's action carries both ends of the leap, and turned down it.
    private void Land()
    {
        if (!Played || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive() || WhomHeLandsOn() is not { } target) return;
        SuperJumpsTarget = target;
        var spot = target.Position;
        TurnBruteJusticeTo(spot);
        bruteJustice.Cast(Actions.SuperJumpLanding, spot);
        var reach = SheetRange(P2ActionId.SuperJumpLanding);
        var verdicts = new Verdicts();
        foreach (var member in world.Party.ActiveMembers().Where(member => !ReferenceEquals(member, target)).ToList())
            if (TeaParty.Apart(member.Position, spot) <= reach)
                verdicts.Kill(member, P2ActionId.SuperJumpLanding, StoodWhereHeLanded);
        verdicts.Deal();
        BruteJustice.Stand(new Placement(spot, bruteJustice.Rotation));
        BruteJusticeLandedOn = spot;
    }

    // -- Apocalyptic Ray --
    // Where the ray fires from and the one way all its hits go: Brute Justice's spot, turned as it starts.
    public Placement? RayFiresFrom { get; private set; }

    // He turns to his target and starts it, its direction set then, and each of its P2Rules.ApocalypticRayHits hits
    // decides who stands in it as it goes out. With no living target it goes the way he faces. UNVERIFIED: whom it is
    // aimed at; the sources say his target or the farthest player, the same direction as the strat is played.
    public void ApocalypticRay(float startsAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(startsAt - P2Duration.BruteJusticeTurnsAhead, () =>
        {
            if (Played) TurnBruteJusticeTo(LivingTarget(BruteJustice)?.Position);
        }, file, line);
        At(startsAt, () =>
        {
            if (!Played || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            TurnBruteJusticeTo(LivingTarget(BruteJustice)?.Position);
            var from = bruteJustice.Placement();
            RayFiresFrom = from;
            bruteJustice.Cast(Actions.ApocalypticRayStart);
            for (var hit = 0; hit < P2Rules.ApocalypticRayHits; hit++)
                world.Events.Add(P2Duration.ApocalypticRayFirstHitAfterItStarts + hit * P2Duration.ApocalypticRayHitEvery, () =>
                {
                    if (Played) CastFromHelper(TeaP2Boss.BruteJustice, Actions.ApocalypticRay, at: from);
                }, file, line);
        }, file, line);
    }

    private static SimCharacter? LivingTarget(TeaBoss boss) => boss.Target is { } target && target.IsAlive() ? target : null;

    // For his model, which shows a turn a flush late: a cast's release plays along the model's facing.
    private void TurnBruteJusticeTo(Vector3? at)
    {
        if (at is not { } spot || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
        if (TeaParty.Apart(bruteJustice.Position, spot) < 0.01f) return;
        bruteJustice.SetPosition(bruteJustice.Placement().Face(spot));
    }

    // -- The end --
    // Both are brought down on the timeline, which ends the run: no hit goes out and nothing is decided from here on. A
    // death a hit dealt before the fall still comes, its damage delay after the hit. Neither dies in the fight: each
    // turns untargetable and they leap away before the next phase, played as both leaving at once (UNVERIFIED when they
    // leave).
    public void BothFall(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            Fallen = true;
            foreach (var boss in new[] { BruteJustice, CruiseChaser })
            {
                boss.Position();
                boss.Leave();
            }
        }, file, line);

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        BruteJustice.Position();
        CruiseChaser.Position();
        if (!Played) return;
        BruteJustice.Tick();
        CruiseChaser.Tick();
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });
}
