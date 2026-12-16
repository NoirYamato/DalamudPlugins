using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP3Actions;

namespace AnoMech.Scenarios.Tea;

// Summon Alexander's add phase and Divine Judgment. He stands north, invincible while Brute Justice stands, and casts
// Divine Judgment's long bar; Brute Justice south-west and Cruise Chaser south-east, each tethered to him. No health is
// played, so each falls on the timeline, Cruise Chaser first, then Brute Justice, who takes his invincibility with him,
// then he, each enrage's bar about half done: Eternal Darkness and Divine Judgment never run out. J Waves stack Brute
// Justice's Damage Up while he stands, only shown. After his fall Alexander counts down, and his last blow kills
// everyone no tank's limit break 3 carries through, short of a tank's invulnerability: its status must have been up
// TankLimitBreak3TakesHold as the blow lands, and still be, so one goes out between 8 and 1 s before it. The party's
// gauge stands full from the run's start.
// Not the fight's: when each falls is the party's doing, cut short so that a run reaches the countdown sooner.
public sealed class TeaP3DivineJudgment(TeaP3AlexanderPrime fight)
{
    internal const string NoTankLimitBreak3 =
        "Took Divine Judgment's last blow without a tank's limit break 3 up: only one, pressed between 8 and 1 s before the blow, carries the party through";
    internal const string TankLimitBreak3TooLate =
        "Took Divine Judgment's last blow with a tank's limit break 3 pressed within a second of it: it takes hold too late";

    private readonly Dictionary<SimCharacter, float> coveredSince = [];
    private readonly Dictionary<TeaBoss, SimTether> tethers = [];
    private SimEnemy? alexander;
    private SimEnemy? countdown;

    // The gauge the client gates a limit break on, full.
    public void TheGaugeStandsFull(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () => fight.World.Party.LimitBreak.Set(P3Rules.LimitBreak3Bars), file, line);

    // Who has had a tank's limit break 3 up since when.
    public void Tick()
    {
        var now = fight.World.Events.Elapsed;
        foreach (var member in fight.World.Party.AllMembers())
        {
            if (Covered(member)) coveredSince.TryAdd(member, now);
            else coveredSince.Remove(member);
        }
    }

    public void MegaHoly(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(fight.Alexander, at, Actions.MegaHoly, file, line);

    public void TimeOfJudgment(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played && fight.Alexander.Enemy is { } alexanderPrime && alexanderPrime.IsAlive())
                fight.World.Map.BattleTalk(P3ActorId.AlexanderPrimeName, P3BattleTalkId.TimeOfJudgment, 4000);
        }, file, line);

    // His swings end with it.
    public void SummonAlexander(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        CastOn(fight.Alexander, at, Actions.SummonAlexander, file, line);
        fight.At(at, fight.AutoAttacks.Stop, file, line);
    }

    // Unseen: he north, invincible, untargetable and off the list, no target shown; the robots on their spots, Brute
    // Justice shown, and the unseen Alexander and the countdown's helper spawned ahead of their casts.
    public void TheAddPhaseLayout(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            fight.Alexander.Stand(P3Geometry.AlexanderPrimeForDivineJudgment);
            fight.Alexander.TurnUntargetable();
            fight.Alexander.Enemy?.SetTarget(null);
            fight.Alexander.Enemy?.AddStatus(P3StatusId.Invincibility);
            foreach (var robot in new[] { fight.BruteJustice, fight.CruiseChaser })
            {
                robot.KeepItsFacing();
                robot.Enemy?.SetTarget(null);
            }
            fight.CruiseChaser.Stand(P3Geometry.CruiseChaserForDivineJudgment);
            fight.BruteJustice.WarpIn(P3Geometry.BruteJusticeForDivineJudgment, targetable: false);
            alexander = Unseen(P3ActorId.AlexanderBase, P3Geometry.AlexanderForTheLastBlow);
            countdown = Unseen(P3ActorId.Helper, P3Geometry.CountdownFrom);
        }, file, line);

    // Brute Justice's J Storm as he and Cruise Chaser show.
    public void JStorm(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            if (fight.BruteJustice.Enemy is { } bruteJustice && bruteJustice.IsAlive()) bruteJustice.Cast(Actions.JStorm);
            fight.Alexander.WarpIn(P3Geometry.AlexanderPrimeForDivineJudgment, targetable: false);
            fight.CruiseChaser.WarpIn(P3Geometry.CruiseChaserForDivineJudgment, targetable: false);
        }, file, line);

    public void HeAndCruiseChaserTurnTargetable(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            fight.Alexander.TurnTargetable();
            fight.CruiseChaser.TurnTargetable();
            fight.World.Map.AddEffect(P3MapEffect.DivineJudgment, P3MapEffect.DivineJudgmentSlot);
        }, file, line);

    // His bar and Eternal Darkness, both robots tethered to him.
    public void DivineJudgmentsBar(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexanderPrime || !alexanderPrime.IsAlive()) return;
            // Shown only: the bar decides nothing, and as an EnemyAction its release, queued for the bar's end, would hold
            // the run open past the last blow once he falls half way through it.
            alexanderPrime.Casting.NativeCast(P3ActionId.DivineJudgment, ActionType.Action, 0f,
                Actions.DivineJudgment.ReleasesAfter() - CastSpec.ActionEffectOffset, interruptible: false, rotation: alexanderPrime.Rotation,
                targetId: alexanderPrime.GameObjectId);
            tethers.Clear();
            foreach (var robot in new[] { fight.BruteJustice, fight.CruiseChaser })
                if (robot.Enemy is { IsActive: true } enemy) tethers[robot] = fight.World.Tether(enemy, alexanderPrime, P3TetherId.Plasmasphere);
            if (fight.CruiseChaser.Enemy is { } cruiseChaser && cruiseChaser.IsAlive()) cruiseChaser.Cast(Actions.EternalDarkness);
            fight.BruteJustice.Enemy?.SetModelState(P3ActorId.BruteJusticeModelStateForDivineJudgment);
        }, file, line);

    public void BruteJusticeTurnsTargetable(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) fight.BruteJustice.TurnTargetable();
        }, file, line);

    // From a helper on his spot, while he stands; his Damage Up a little later.
    public void JWave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at, () =>
        {
            if (fight.Played && Stands(fight.BruteJustice) is { } bruteJustice)
                bruteJustice.CastFromHelper(Actions.JWave, at: bruteJustice.Placement());
        }, file, line);
        fight.At(at + P3Duration.DamageUpAfterAJWave, () =>
        {
            if (fight.Played) Stands(fight.BruteJustice)?.AddStatus(P3StatusId.DamageUpStacking);
        }, file, line);
    }

    public void CruiseChaserFalls(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) RobotFalls(fight.CruiseChaser);
        }, file, line);

    public void BruteJusticeFalls(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            RobotFalls(fight.BruteJustice);
            fight.Alexander.Enemy?.RemoveStatus(P3StatusId.Invincibility);
        }, file, line);

    // His bar cut, from which nothing more of his hits or decides; the success, the countdown and the last blow follow.
    public void HeFalls(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            if (fight.Alexander.Enemy is { IsCasting: true } alexanderPrime) alexanderPrime.Casting.Cancel(CastCancelReason.Interrupted);
            foreach (var tether in tethers.Values) tether.Despawn();
            tethers.Clear();
            fight.HeHasFallen();
        }, file, line);

    public void Success(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Over && fight.Alexander.Enemy is { IsActive: true } alexanderPrime) alexanderPrime.Cast(Actions.DivineJudgmentSuccess);
        }, file, line);

    // The countdown's cast at the middle, and its first line.
    public void CountdownBegins(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Over) return;
            if (countdown is { IsActive: true }) countdown.Cast(Actions.DivineJudgmentCountdown, System.Numerics.Vector3.Zero);
            Says(P3BattleTalkId.ExecutingJudgment, 4000);
        }, file, line);

    public void HeVanishes(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Over) fight.Alexander.WarpOut();
        }, file, line);

    public void Counts(float at, uint battleTalkId, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Over) Says(battleTalkId, 1000);
        }, file, line);

    public void LastBlow(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Over) return;
            fight.Presses.CatchUp();
            Tick();
            alexander?.Cast(Actions.DivineJudgmentsLastBlow);
            var now = fight.World.Events.Elapsed;
            var verdicts = new Verdicts();
            foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive() && !TeaParty.Invulnerable(member)).ToList())
            {
                if (!coveredSince.TryGetValue(member, out var since))
                    verdicts.Kill(member, P3ActionId.DivineJudgmentsLastBlow, NoTankLimitBreak3);
                else if (since > now - P3Duration.TankLimitBreak3TakesHold)
                    verdicts.Kill(member, P3ActionId.DivineJudgmentsLastBlow, TankLimitBreak3TooLate);
            }
            fight.World.Events.Add(P3Duration.LastBlowDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    private static bool Covered(SimCharacter member) => P3PlayerActionId.TankLimitBreak3.Values.Any(member.HasStatus);

    private static SimEnemy? Stands(TeaBoss boss) => boss.Enemy is { IsActive: true, Targetable: true } enemy && enemy.IsAlive() ? enemy : null;

    // Its casts cut, untargetable, off the list and away, its tether gone.
    private void RobotFalls(TeaBoss robot)
    {
        if (tethers.Remove(robot, out var tether)) tether.Despawn();
        if (robot.Enemy is not { IsActive: true } enemy) return;
        if (enemy.IsCasting) enemy.CancelCast(CastCancelReason.Interrupted);
        robot.WarpOut();
    }

    private void Says(uint battleTalkId, uint durationMs)
        => fight.World.Map.BattleTalk(P3ActorId.CountdownSpeaker, battleTalkId, durationMs);

    private SimEnemy? Unseen(uint bnpcBaseId, Core.Game.Placement at) => fight.World.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: bnpcBaseId,
        NameId: P3ActorId.AlexanderName,
        Level: TeaConstants.Level,
        Targetable: false,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.InvisibleHelper,
        Placement: at));

    private void CastOn(TeaBoss boss, float at, Core.EnemyActions.EnemyAction action, string file, int line)
        => fight.At(at, () =>
        {
            if (fight.Played && boss.Enemy is { } enemy && enemy.IsAlive()) enemy.Cast(action);
        }, file, line);
}
