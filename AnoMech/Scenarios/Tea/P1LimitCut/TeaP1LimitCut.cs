using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Scenarios.Tea.P1LimitCut;

// The intermission after Living Liquid, on its own clock: 0 is 8 s before the first Hawk Blaster, and J Kick goes off at
// 34.05. Brute Justice and Cruise Chaser turning targetable isn't played. A mistake kills whoever made it, with the
// reason. Both scenarios that play it hand it a start on the run's clock: the standalone one 0, P1 its Limit Cut part's.
public sealed class TeaP1LimitCut
{
    private readonly SimWorld world;
    private readonly SimParty party;
    private readonly TeaP1LimitCutState state;
    private readonly SpawnedHelperPool helpers;
    private readonly EnemyAction alphaSword;
    private readonly EnemyAction superBlasstyCharge;

    private SimEnemy? cruiseChaser;
    private SimEnemy? bruteJustice;
    private SimCharacter? landedBehind;
    private SimCharacter? aimedAt;

    private static readonly Vector3 BruteJusticeLandsAt = new(-6f, 0f, 0f);

    public TeaP1LimitCut(SimWorld world, TeaP1LimitCutState state, TeaPresses presses)
    {
        this.world = world;
        party = world.Party;
        this.state = state;
        alphaSword = TeaP1Actions.AlphaSword(presses);
        superBlasstyCharge = TeaP1Actions.SuperBlasstyCharge(presses);
        helpers = new SpawnedHelperPool(world, Helper(P1BNpcNameId.CruiseChaser), P1Rules.LimitCutHelpers);
    }

    public int BusyHelperPeak => helpers.PeakBusy;

    public string Roll => $"first blasters {state.FirstBlasters}, numbers "
                          + string.Join(" ", state.Numbers.Select((role, k) => $"{k + 1}={role}"));

    // Casts on an actor spawned the same frame play no animation, so everything that casts is spawned well before its
    // first cast. Brute Justice casts J Kick himself in the fight, from where he lands. He isn't drawn here, so an
    // unseen helper under his name casts it from there.
    public void SpawnActors()
    {
        cruiseChaser = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.CruiseChaser,
            NameId: P1BNpcNameId.CruiseChaser,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f)));
        bruteJustice = world.SpawnEnemy(Helper(P1BNpcNameId.BruteJustice) with { Placement = new Placement(BruteJusticeLandsAt, 0f) });
        helpers.Spawn();
    }

    // Every beat at `start` plus its time on Limit Cut's clock, as a Living Liquid part is played.
    public void Play(float start)
    {
        landedBehind = aimedAt = null;
        world.Events.Add(start + 2.87f, () => cruiseChaser?.BattleTalk(TeaConstants.BattleTalkId.DesignationBlassty, P1Duration.LineShowsForMs));
        // The first two show together.
        for (var k = 0; k < state.Numbers.Count; k++)
        {
            var number = k + 1;
            world.Events.Add(start + 5.95f + Math.Max(0, k - 1) * P1Duration.NumberSpacing, () => ShowNumber(number));
        }
        world.Events.Add(start + 8.0f, () => HawkBlasterPair(0));
        world.Events.Add(start + 10.2f, () => HawkBlasterPair(1));
        world.Events.Add(start + 12.4f, () => HawkBlasterPair(2));
        world.Events.Add(start + 15.4f - P1Duration.CruiseChaserLandsBeforeAlphaSword, () => LandBehind(1));
        world.Events.Add(start + 14.6f, () => HawkBlasterPair(3));
        // The release plays along the model's facing, which a turn only reaches a flush later, so each hit is turned
        // 0.1 s ahead for the model and again as it goes off for its area.
        world.Events.Add(start + 15.3f, FaceWhomHeLandedBehind);
        world.Events.Add(start + 15.4f, AlphaSword);
        world.Events.Add(start + 16.8f, HawkBlasterInTheMiddle);
        world.Events.Add(start + 16.8f, () => AimAt(2));
        world.Events.Add(start + 16.9f, SuperBlasstyCharge);
        world.Events.Add(start + 20.05f - P1Duration.CruiseChaserLandsBeforeAlphaSword, () => LandBehind(3));
        world.Events.Add(start + 19.0f, () => HawkBlasterPair(4));
        world.Events.Add(start + 19.95f, FaceWhomHeLandedBehind);
        world.Events.Add(start + 20.05f, AlphaSword);
        world.Events.Add(start + 21.2f, () => HawkBlasterPair(5));
        world.Events.Add(start + 21.45f, () => AimAt(4));
        world.Events.Add(start + 21.55f, SuperBlasstyCharge);
        world.Events.Add(start + 23.45f, () => HawkBlasterPair(6));
        world.Events.Add(start + 24.7f - P1Duration.CruiseChaserLandsBeforeAlphaSword, () => LandBehind(5));
        world.Events.Add(start + 24.6f, FaceWhomHeLandedBehind);
        world.Events.Add(start + 24.7f, AlphaSword);
        world.Events.Add(start + 25.6f, () => HawkBlasterPair(7));
        world.Events.Add(start + 26.1f, () => AimAt(6));
        world.Events.Add(start + 26.2f, SuperBlasstyCharge);
        world.Events.Add(start + 27.8f, HawkBlasterInTheMiddle);
        world.Events.Add(start + 29.35f - P1Duration.CruiseChaserLandsBeforeAlphaSword, () => LandBehind(7));
        world.Events.Add(start + 29.25f, FaceWhomHeLandedBehind);
        world.Events.Add(start + 29.35f, AlphaSword);
        world.Events.Add(start + 30.75f, () => AimAt(8));
        world.Events.Add(start + 30.85f, SuperBlasstyCharge);
        world.Events.Add(start + 32.85f, HisVulnerabilitiesGoAsLimitCutEnds);
        world.Events.Add(start + 33.95f, () => bruteJustice?.BattleTalk(TeaConstants.BattleTalkId.BruteJusticeArrives, P1Duration.LineShowsForMs));
        world.Events.Add(start + 34.05f, () => bruteJustice?.Cast(TeaP1Actions.JKick));
    }

    private static EnemySpawnConfig Helper(uint nameId) => new(
        BNpcBaseId: P1BNpcBaseId.Helper,
        NameId: nameId,
        Level: Level,
        Targetable: false,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(Vector3.Zero, 0f));

    private void ShowNumber(int number)
    {
        if (party.Get(state.Numbers[number - 1]) is { } member && member.IsAlive())
            member.AttachLockonVfx(P1LockonId.LimitCutNumbers[number - 1]);
    }

    private void HawkBlasterPair(int index)
    {
        var (a, b) = state.HawkBlasterPair(index);
        HawkBlasterAt(a);
        HawkBlasterAt(b);
    }

    private void HawkBlasterInTheMiddle() => HawkBlasterAt(Vector3.Zero);

    private void HawkBlasterAt(Vector3 centre) => helpers.Cast(TeaP1Actions.HawkBlaster, centre, new Placement(centre, 0f));

    // A dead number's hit goes to another living player: UNVERIFIED that each is as likely. Dead means fallen: a
    // number a Hawk Blaster killed less than its damage delay ago still draws its own hit.
    private SimCharacter? Target(int number)
    {
        if (party.Get(state.Numbers[number - 1]) is { } numbered && numbered.IsAlive()) return numbered;
        var alive = party.ActiveMembers().Where(m => m.IsAlive()).ToArray();
        return alive.Length == 0 ? null : state.PickRandom(alive);
    }

    // Behind is the reverse of the way the player faces as he lands. The fight plays the same timeline on him at
    // every landing; with a warp-in at the first landing alone the client left him unseen at the later ones.
    private void LandBehind(int number)
    {
        landedBehind = null;
        if (cruiseChaser is null || Target(number) is not { } target) return;
        cruiseChaser.SetPosition(target.Placement().MoveForward(-state.CruiseChaserLandsBehind));
        landedBehind = target;
        cruiseChaser.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    // UNVERIFIED: he cleaves through that player wherever it has stepped since he landed, not on along the facing
    // he landed with, so a number can't walk out of its own cleave.
    private void FaceWhomHeLandedBehind() => Face(landedBehind);

    private void AlphaSword()
    {
        if (landedBehind is null) return;
        Face(landedBehind);
        cruiseChaser?.Cast(alphaSword);
    }

    // He charges from where he cleaved and stays there.
    private void AimAt(int number)
    {
        aimedAt = landedBehind is null ? null : Target(number);
        Face(aimedAt);
    }

    private void SuperBlasstyCharge()
    {
        if (aimedAt is null) return;
        Face(aimedAt);
        cruiseChaser?.Cast(superBlasstyCharge);
    }

    private void HisVulnerabilitiesGoAsLimitCutEnds()
    {
        foreach (var member in party.ActiveMembers())
        {
            member.RemoveStatus(P1StatusId.MagicVulnerabilityUp);
            member.RemoveStatus(P1StatusId.PhysicalVulnerabilityUp);
        }
    }

    private void Face(SimCharacter? target)
    {
        if (cruiseChaser is not null && target is not null && target.IsAlive())
            cruiseChaser.SetPosition(cruiseChaser.Placement().Face(target.Position));
    }
}
