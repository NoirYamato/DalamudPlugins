using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Tests;

// What each mechanic punishes, one mistake at a time.
public partial class TfvScenarioTests
{
    private readonly record struct Step(float At, Action<ScenarioProbe> Do);

    // The human off the strat from `from` on, and what is done to the run on the fight's clock after that.
    private static Played Broken(PartyRole player, TfvPart part, float from, float until, IReadOnlyList<Step> steps, bool passes = false, bool mitigates = false,
        bool god = false, Action<TfvStateOverrides>? pins = null)
    {
        var starts = TfvParts.FightClock(part);
        return Play(part, Random.Shared.Next(), o => { Rolled(o); pins?.Invoke(o); }, player, [new Takeover(from - starts, null)], until - starts,
            passes: passes, mitigates: mitigates, god: god, probe: p =>
            {
                foreach (var step in steps)
                    if (p.Crossed(step.At - starts)) step.Do(p);
            });
    }

    private static Step Puts(float at, PartyRole role, float x, float z) => new(at, p => Stand(p, role, new(x, z)));

    private static Step Puts(float at, PartyRole role, Func<ScenarioProbe, Vector2> to) => new(at, p => Stand(p, role, to(p)));

    private static void AssertKills(Played run, uint action, params PartyRole[] roles)
    {
        Assert.That(run.Deaths, Is.Not.Empty, $"nobody died; {string.Join("; ", run.Failures)}");
        Assert.That(run.Deaths.Where(death => death.ActionId == action).Select(death => death.Role), Is.EquivalentTo(roles), string.Join("; ", run.Deaths.Select(death => $"{death.Role} {death.ActionId} {death.Time:F2} {death.Cause}")));
        Assert.That(run.Deaths[0].ActionId, Is.EqualTo(action), "first");
    }

    private static List<PartyRole> Given(Played run, ushort status) =>
        run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{status}" && run.Seats.ContainsKey(r["actor"])).Select(r => run.Seats[r["actor"]]).ToList();

    private static void Press(ScenarioProbe p, uint actionId, SimCharacter? at = null) =>
        ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, at is null ? 0ul : (ulong)at.GameObjectId));

    private static Vector2 At(ScenarioProbe p, PartyRole role) => Flat(p.Member(role)!.Position);

    private static Vector2 LastGap(ScenarioProbe p, int time) => State(p).Bounds[time].LastGaps[0];

    // ---- where the edge of an attack is

    // The human put just inside it is hit, and just outside it is not. `Before` is where it stands until then, for the walls.
    public sealed record Edge(string Name, PartyRole Player, TfvPart Part, float At, float In, float Out, uint Action, float Goes)
    {
        internal Func<ScenarioProbe, float, Vector2> Spot { get; init; } = (_, far) => new Vector2(far, 8f);
        internal (float At, Func<ScenarioProbe, float, Vector2> To)? Before { get; init; }
        internal PartyRole[] Also { get; init; } = [];
        internal string? Rule { get; init; }

        public override string ToString() => Name;
    }

    private static readonly Edge[] Edges =
    [
        new("Scourging Blaze beside the safe spot", MeleeDpsA, TfvPart.Pull, 52.7f, 10.4f, 11.6f, 0, 58f)
            { Spot = (p, far) => new(State(p).Blazes[0].Safe.X, MathF.Sign(State(p).Blazes[0].Safe.Y) * far), Rule = "Scourging Blaze runs out" },
        // As near the edge as the walls let anybody.
        new("the middle after Bounds of Sin", MeleeDpsA, TfvPart.Pull, 40.4f, 4.4f, 9.6f, ActionId.BoundsCircle, 40.79f)
            { Spot = (p, far) => LastGap(p, 0) * far, Before = (38.6f, (p, far) => LastGap(p, 0) * (far > TfvBoundsRoll.Ring ? 11.3f : 0f)) },
        new("all but the middle after Bounds of Sin", RegenHealer, TfvPart.HellishEarth, 202f, 9.6f, 4.4f, ActionId.BoundsDonut, 202.37f)
            { Spot = (p, far) => LastGap(p, 1) * far, Before = (200.2f, (p, far) => LastGap(p, 1) * (far > TfvBoundsRoll.Ring ? 11.3f : 0f)) },
        new("the Blade through the middle", PhysRangedDps, TfvPart.Pull, 61.6f, 7.2f, 7.8f, ActionId.BladeShortHit, 61.95f),
        new("the Blades on both sides", PhysRangedDps, TfvPart.CrimeAndPunishment, 245.2f, 5.3f, 4.7f, ActionId.BladeLongHit, 245.51f),
        new("a Ball of Fire", MeleeDpsA, TfvPart.Pull, 66.8f, 5.7f, 6.3f, ActionId.FirePuddle, 67.17f) { Spot = FromTheFires },
        new("an Eruption", MeleeDpsA, TfvPart.HellishEarth, 127f, 5.7f, 6.3f, ActionId.Eruption, 127.42f)
            { Spot = (_, far) => new(17f, -11f + far), Before = (124.2f, (_, _) => new(17f, -11f)) },
        // The tank stands on its own cross already. The melee is put there bound, as the bots step off anybody who still walks.
        new("the cross of whoever the tank was chained to", MeleeDpsA, TfvPart.SearingChains, 78.5f, -7.4f, -6.6f, ActionId.SearingCross, 79.6f)
            { Spot = (p, far) => BoundAt(p, MeleeDpsA, new(far, 1f)), Also = [MainTank] },
    ];

    private static Vector2 BoundAt(ScenarioProbe p, PartyRole role, Vector2 at)
    {
        State(p).Fight.Binds.HoldAt(p.Member(role)!, at);
        return at;
    }

    // From where all four fires are about to go off, toward the middle.
    private static Vector2 FromTheFires(ScenarioProbe p, float far)
    {
        var fires = State(p).Fight.Combos.Puddles;
        Assert.That(fires, Has.Count.EqualTo(4));
        var from = fires[0];
        var toward = new Vector2(0f, -MathF.Sign(from.Y));
        for (var step = 0f; step < 12f; step += 0.05f)
            if (fires.Min(fire => Vector2.Distance(fire, from + toward * step)) >= far) return from + toward * step;
        throw new InvalidOperationException("no spot");
    }

    private static Played AtTheEdge(Edge edge, float far, bool passes)
    {
        List<Step> steps = [Puts(edge.At, edge.Player, p => edge.Spot(p, far))];
        if (edge.Before is { } before) steps.Add(Puts(before.At, edge.Player, p => before.To(p, far)));
        return Broken(edge.Player, edge.Part, (edge.Before?.At ?? edge.At) - 0.05f, edge.Goes + 1.1f, steps, passes);
    }

    [TestCaseSource(nameof(Edges))]
    public void JustInsideAnAttackIsHit(Edge edge)
    {
        var run = AtTheEdge(edge, edge.In, passes: false);
        if (edge.Rule is { } rule) Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(rule))), Is.EqualTo(new[] { (edge.Player, true) }));
        else AssertKills(run, edge.Action, [edge.Player, .. edge.Also]);
    }

    [TestCaseSource(nameof(Edges))]
    public void JustOutsideItIsNot(Edge edge) => AtTheEdge(edge, edge.Out, passes: true);

    // Only a tank lives through one, with a Damage Down. The tail sweeps to the south-west from the gaol's middle.
    [TestCase(4.2f, 1)]
    [TestCase(4.8f, 0)]
    public void TheTailLeavesTheTankADamageDown(float fromItsMiddle, int hit)
    {
        var way = Vector2.Normalize(new Vector2(-1f, -1f));
        var run = Broken(MainTank, TfvPart.HellishEarth, 133.4f, 134.6f, [Puts(133.5f, MainTank, _ => Geometry.Gaol + way * fromItsMiddle)]);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(Given(run, StatusId.DamageDown), Is.EqualTo(Enumerable.Repeat(MainTank, hit)));
        Assert.That(run.Failures, Is.EqualTo(Enumerable.Repeat($"Tank: {TfvActions.LashingsTail.DeathExplanation}", hit)));
    }

    // ---- Bounds of Sin

    [Test]
    public void AnIcicleFailsTheRunAndLeavesNoDamageDown()
    {
        var run = Broken(MeleeDpsA, TfvPart.Pull, 38.5f, 40f, [Puts(39.1f, MeleeDpsA, p => LastGap(p, 0) * 9.6f)]);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(Given(run, StatusId.DamageDown), Is.Empty);
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Melee: {TfvActions.BoundsIcicle.DeathExplanation}" }));
    }

    [Test]
    public void AWallThatStandsLetsNobodyThrough([Values] bool stands, [Values] bool fromOutside, [Values] bool justPastItsMiddle)
    {
        var far = 0f;
        var (from, to) = (fromOutside, justPastItsMiddle) switch { (true, false) => (9.7f, 3f), (true, true) => (9.7f, 6.7f), (false, false) => (4.3f, 11f), _ => (4.3f, 7.3f) };
        Broken(MeleeDpsA, TfvPart.Pull, 37.5f, 38.9f,
        [
            Puts(37.6f, MeleeDpsA, p => TfvBoundsRoll.WayOf(State(p).Bounds[0].Landings[stands ? 1 : 3][0]) * (fromOutside ? 11.3f : 0f)),
            // The second pair has landed by now and the fourth hasn't.
            Puts(38.4f, MeleeDpsA, p => TfvBoundsRoll.WayOf(State(p).Bounds[0].Landings[stands ? 1 : 3][0]) * from),
            Puts(38.5f, MeleeDpsA, p => TfvBoundsRoll.WayOf(State(p).Bounds[0].Landings[stands ? 1 : 3][0]) * to),
            new(38.6f, p => far = At(p, MeleeDpsA).Length()),
        ]);
        Assert.That(far, Is.EqualTo(stands ? TfvBoundsRoll.Ring + (fromOutside ? 2.5f : -2.5f) : to).Within(0.05f));
    }

    // Into a wall from all round its near side, and away again.
    [Test]
    public void AWallLetsGoOfWhoeverTurnsBack([Values] bool fromOutside, [Range(0, 5)] int angle)
    {
        const float every = 0.02f, takes = 0.4f, stride = 0.15f;
        // There before the first wall is.
        List<Step> steps = [Puts(37.6f, MeleeDpsA, p => TfvBoundsRoll.WayOf(State(p).Bounds[0].Landings[0][0]) * (fromOutside ? 11.3f : 0f))];
        List<float> gotAwayTo = [];
        for (var i = 0; i < 5; i++)
        {
            var starts = 38.45f + i * (takes + every);
            var bearing = (5 * angle + i - 14.5f) / 14.5f * (fromOutside ? 50f : 25f) * MathF.PI / 180f;
            Vector2 Wall(ScenarioProbe p) => TfvBoundsRoll.WayOf(State(p).Bounds[0].Landings[0][0]) * TfvBoundsRoll.Ring;
            Vector2 Away(ScenarioProbe p) => Vector2.Transform(Vector2.Normalize(Wall(p)) * (fromOutside ? 1f : -1f), Matrix3x2.CreateRotation(bearing));
            steps.Add(Puts(starts, MeleeDpsA, p => Wall(p) + Away(p) * 3.2f));
            for (var t = every; t < takes; t += every)
            {
                var way = t < takes / 2f ? -stride : stride;
                steps.Add(new(starts + t, p => Stand(p, MeleeDpsA, At(p, MeleeDpsA) + Away(p) * way)));
            }
            steps.Add(new(starts + takes, p => gotAwayTo.Add(Vector2.Distance(At(p, MeleeDpsA), Wall(p)))));
        }
        Broken(MeleeDpsA, TfvPart.Pull, 37.5f, 40.7f, steps, god: true);
        Assert.That(gotAwayTo, Has.Count.EqualTo(5).And.All.GreaterThan(3.6f));
    }

    // ---- towers and rings

    [TestCase(1.8f, false)]
    [TestCase(2.2f, true)]
    public void ATowerNobodyStandsInCostsEveryone(float off, bool empty)
    {
        var run = Broken(PhysRangedDps, TfvPart.Pull, 45.6f, 47.2f, [Puts(45.7f, PhysRangedDps, _ => TfvTowers.SouthWest + new Vector2(off, 0f))]);
        AssertCostsEveryone(run, empty, "1 of the four towers");
    }

    [Test]
    public void ATowerDoesNotCountWithoutLightVengeance()
        => AssertCostsEveryone(Broken(PhysRangedDps, TfvPart.Pull, 45.6f, 47.2f, [new(45.7f, p => State(p).Fight.Vengeance.Give(p.Member(PhysRangedDps)!, TfvColour.Dark))]), true, "1 of the four towers");

    private static void AssertCostsEveryone(Played run, bool costs, string why)
    {
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(Given(run, StatusId.DamageDown), costs ? Is.EquivalentTo(All) : Is.Empty);
        Assert.That(run.Failures, costs ? Has.Count.EqualTo(1).And.All.Contain(why) : Is.Empty);
    }

    [Test]
    public void ARingThatTouchesNoOtherKillsEveryone()
    {
        var run = Broken(PhysRangedDps, TfvPart.Pull, 41.5f, 43.2f, [Puts(41.6f, PhysRangedDps, _ => new(17f, 12f))]);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(All));
        Assert.That(run.Deaths.Select(death => death.ActionId).Distinct(), Is.SubsetOf(new uint?[] { ActionId.DarkRingFails, ActionId.LightRingFails }));
        Assert.That(Shown(run, OnAnActor, 0, VfxId.RingsMet).Select(r => run.Seats[r["actor"]]), Is.Not.Empty.And.None.EqualTo(PhysRangedDps));
    }

    // ---- the Blade's company

    [Test]
    public void ABallOfFireLeavesTheTankSuppurating()
    {
        var run = Broken(MainTank, TfvPart.Pull, 64.5f, 68f, [Puts(64.6f, MainTank, _ => new(12f, 0f))]);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That((Given(run, StatusId.DamageDown), Given(run, StatusId.Suppuration)), Is.EqualTo((new List<PartyRole>(), new List<PartyRole> { MainTank })));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Tank: {TfvActions.FirePuddle.DeathExplanation}" }));
    }

    [TestCase(0.2f, false)]
    [TestCase(0.5f, true)]
    public void AStepUnderChainsOfCondemnationFailsTheRun(float step, bool fails)
    {
        var run = Broken(PhysRangedDps, TfvPart.CrimeAndPunishment, 242f, 245.2f, [Puts(243.5f, PhysRangedDps, p => At(p, PhysRangedDps) + new Vector2(step, 0f))]);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(run.Failures, fails ? Is.EqualTo(new[] { "Ranged: moved under Chains of Condemnation; stand still for the two seconds after its bar" }) : Is.Empty);
    }

    // ---- Searing Chains and Spinelash

    [Test]
    public void AChainNobodyBreaksKillsBothOfItsEnds()
    {
        var run = Broken(MeleeDpsA, TfvPart.SearingChains, 73f, 79f, [.. Enumerable.Range(0, 60).Select(i => Puts(73.1f + i * 0.1f, MeleeDpsA, p => At(p, MainTank)))]);
        AssertKills(run, ActionId.BurningChains, MainTank, MeleeDpsA);
        Assert.That(Times(run, "ability", ActionId.BurningChains).Select(at => at + TfvParts.FightClock(TfvPart.SearingChains)), Is.EqualTo(new[] { 77.6f, 77.6f }).Within(0.08f));
    }

    [TestCase(19.5f, true)]
    [TestCase(20.5f, false)]
    public void AChainBreaksPastTwentyYalms(float apart, bool holds)
    {
        var held = false;
        // Off the way of the healer and the ranged, whose own chain breaks by itself.
        Broken(MeleeDpsA, TfvPart.SearingChains, 73f, 74.7f, [.. Enumerable.Range(0, 5).Select(i => new Step(74.1f + i * 0.1f, p =>
        {
            Stand(p, MainTank, new(-apart / 2f, 0f));
            Stand(p, MeleeDpsA, new(apart / 2f, 0f));
        })), new(74.6f, p => held = State(p).Fight.Chains.Hold(p.Member(MeleeDpsA)))]);
        Assert.That(held, Is.EqualTo(holds));
    }

    // The tank behind the three others at the last moment, of whom the marked one is held where it stood.
    [Test]
    public void SpinelashKillsWhoeverStandsBeforeTheTank()
        => AssertKills(Broken(MainTank, TfvPart.SearingChains, 92.2f, 94.3f, [Puts(92.3f, MainTank, p => At(p, MeleeDpsA) + new Vector2(0f, 9f))]), ActionId.SpinelashHit, PhysRangedDps);

    [Test]
    public void AnUncoveredSpinelashKillsTheTank()
        => AssertKills(Broken(MainTank, TfvPart.SearingChains, 92.2f, 94.3f, [], mitigates: true), ActionId.SpinelashHit, MainTank);

    [TestCase(3.7f, true)]
    [TestCase(4.3f, false)]
    public void StandingOutsideSpinelashCostsNothing(float off, bool inside)
    {
        var run = Broken(MeleeDpsA, TfvPart.SearingChains, 92.2f, 94.3f, [Puts(92.3f, MeleeDpsA, p => new(State(p).Fight.Grief!.Position.X + off, At(p, MeleeDpsA).Y))], passes: true);
        Assert.That(HitBy(run, ActionId.SpinelashHit).Contains(MeleeDpsA), Is.EqualTo(inside), string.Join(" ", run.Rows.Where(r => r["id"] == $"{ActionId.SpinelashHit}").Select(r => string.Join(",", r.Values))));
    }

    // The others are held outside it, the bots' own place being in it.
    [TestCase(true)]
    [TestCase(false)]
    public void ATankAloneInSpinelashLivesOnlyThroughAnInvulnerability(bool invulnerable)
    {
        const uint holmgang = 43;
        var run = Broken(MainTank, TfvPart.SearingChains, 91.2f, 94.3f,
        [
            .. invulnerable ? [new(91.5f, p => Press(p, holmgang))] : Array.Empty<Step>(),
            .. Enumerable.Range(0, 7).Select(i => new Step(92.3f + i * 0.1f, p =>
            {
                var line = State(p).Fight.Grief!.Position.X;
                foreach (var role in All.Skip(1)) Stand(p, role, BoundAt(p, role, new(line - MathF.CopySign(6f, line), At(p, role).Y)));
            })),
        ]);
        Assert.That(HitBy(run, ActionId.SpinelashHit), Is.EqualTo(new[] { MainTank }));
        if (invulnerable) Assert.That(run.Deaths, Is.Empty);
        else AssertKills(run, ActionId.SpinelashHit, MainTank);
    }

    private static List<PartyRole> HitBy(Played run, uint action) =>
        run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{action}").SelectMany(r => r["targets"].Split(' ')).Where(run.Seats.ContainsKey).Select(id => run.Seats[id]).ToList();

    // The melee is marked the second time, with the western window gone and the middle and the eastern still there.
    [TestCase(-13.4f, "already broken", true)]
    [TestCase(7f, "broke both", false)]
    [TestCase(5.5f, null, false)]
    [TestCase(1f, null, false)]
    public void EachSpinelashNeedsAWindowOfItsOwn(float x, string? why, bool damageDown)
    {
        var run = Broken(MeleeDpsA, TfvPart.CrimeAndPunishment, 259.5f, 271f, [Puts(262f, MeleeDpsA, _ => new(x, 0f))]);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(run.Failures, why is null ? Is.Empty : Has.Count.EqualTo(1).And.All.Contain(why));
        Assert.That(Given(run, StatusId.DamageDown), damageDown ? Is.EquivalentTo(All) : Is.Empty);
    }

    [Test]
    public void BothBossesStandWhereTheMarkedOneDoesAndGoBack()
    {
        Dictionary<float, Vector2[]> stood = [];
        List<(float At, float Grief, float Eater)> back = [];
        List<float> facing = [];
        Broken(MeleeDpsA, TfvPart.CrimeAndPunishment, 259.5f, 275f,
        [
            Puts(262f, MeleeDpsA, _ => new(12f, 0f)),
            .. Enumerable.Range(0, 150).Select(i => new Step(259.6f + i * 0.1f, p =>
            {
                var (grief, eater) = (State(p).Fight.Grief!, State(p).Fight.Eater!);
                facing.AddRange([grief.Rotation, eater.Rotation]);
                if (State(p).Fight.Now > 269.9f) back.Add((State(p).Fight.Now, grief.Position.X, eater.Position.X));
            })),
            .. new[] { 259.4f, 268f, 274.5f }.Select(at => new Step(at, p => stood[at] = [Flat(State(p).Fight.Grief!.Position), Flat(State(p).Fight.Eater!.Position)])),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(stood[259.4f], Is.EqualTo(new[] { Geometry.Grief, Geometry.Eater }));
            Assert.That(stood[268f].Select(at => at.X), Has.All.EqualTo(12f).Within(0.1f));
            Assert.That(stood[268f].Select(at => at.Y), Is.EqualTo(new[] { -30f, -15f }).Within(0.01f), "along their wall");
            Assert.That(stood[274.5f].Select(at => at.X), Has.All.EqualTo(0f).Within(0.1f), "back in the middle");
            Assert.That(facing, Has.All.EqualTo(0f).Within(0.01f), "south all the while");
            Assert.That(back, Has.All.Matches<(float, float Grief, float Eater)>(at => MathF.Abs(at.Grief - at.Eater) < 0.05f), "side by side");
            Assert.That(back.First(at => at.Grief < 0.5f).At, Is.EqualTo(272.15f).Within(0.25f), "home");
        });
    }

    // ---- the gaol

    private const uint SecondWind = 7541, CureIi = 135;

    // The tank waits in the south-western corner.
    [TestCase(20.5f, true)]
    [TestCase(21.5f, false)]
    public void AHealUnderTheShacklesGoesOffRoundTheHealer(float fromTheTank, bool reaches)
    {
        var run = Broken(RegenHealer, TfvPart.HellishEarth, 112f, 114f,
            [new(112.2f, p => Stand(p, RegenHealer, At(p, MainTank) + new Vector2(fromTheTank, 0f))), new(112.4f, p => Press(p, CureIi, p.Member(RegenHealer)))]);
        AssertGoesOffOnTheTank(run, reaches, TfvActions.PenitenceOfHealing);
    }

    [TestCase(7.6f, true)]
    [TestCase(8.4f, false)]
    public void AnAbilityUnderTheShacklesGoesOffRoundWhoeverUsesIt(float fromTheTank, bool reaches)
    {
        var run = Broken(MeleeDpsA, TfvPart.HellishEarth, 112f, 114f,
            [new(112.2f, p => Stand(p, MeleeDpsA, At(p, MainTank) + new Vector2(fromTheTank, 0f))), new(112.4f, p => Press(p, SecondWind))]);
        AssertGoesOffOnTheTank(run, reaches, TfvActions.PenitenceOfAbilities);
    }

    private static void AssertGoesOffOnTheTank(Played run, bool reaches, EnemyAction action)
    {
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(Times(run, "ability", action.ActionId), Has.Count.EqualTo(1));
        Assert.That(Given(run, StatusId.DamageDown), reaches ? Is.EqualTo(new[] { MainTank }) : Is.Empty);
        Assert.That(run.Failures, reaches ? Is.EqualTo(new[] { $"Tank: {action.DeathExplanation}" }) : Is.Empty);
    }

    private const uint Regen = 137, PhysisIi = 24302, Asylum = 3569, Bloodbath = 7542;

    // What heals later, or from the floor, doesn't.
    [Test]
    public void ARegenUnderTheShacklesSetsNothingOff()
    {
        var run = Broken(RegenHealer, TfvPart.HellishEarth, 112f, 114.5f,
            [new(112.4f, p => Press(p, Regen, p.Member(RegenHealer))), new(112.8f, p => Press(p, Asylum)), new(113.2f, p => Press(p, PhysisIi, p.Member(RegenHealer)))], passes: true);
        Assert.That(Times(run, "ability", ActionId.PenitenceHealing), Is.Empty);
    }

    // Two abilities in one weave are one to the Shackles.
    [TestCase(0.7f, 1)]
    [TestCase(2.3f, 2)]
    public void TheShacklesGoOffOnceInTwoSeconds(float apart, int times)
    {
        var run = Broken(MeleeDpsA, TfvPart.HellishEarth, 112f, 116f,
            [Puts(112.2f, MeleeDpsA, _ => new(16f, 10f)), new(112.4f, p => Press(p, SecondWind)), new(112.4f + apart, p => Press(p, Bloodbath))], passes: true);
        Assert.That(Times(run, "ability", ActionId.PenitenceAbilities).Select(at => at + TfvParts.FightClock(TfvPart.HellishEarth)),
            Is.EqualTo(new[] { 113f, 113f + apart }.Take(times)).Within(0.05f));
    }

    // Before the Shackles are up and after they are gone.
    [TestCase(TfvPart.HellishEarth, 107f)]
    [TestCase(TfvPart.CrimeAndPunishment, 226f)]
    public void WithoutTheShacklesAHealIsAHeal(TfvPart part, float at)
        => Broken(RegenHealer, part, at - 0.5f, at + 1f, [new(at, p => Press(p, CureIi, p.Member(RegenHealer)))], passes: true);

    // It holds the one it was made for: whoever was drawn in as well walks out again, and nobody walks in.
    [TestCase(5f, 7f, false)]
    [TestCase(7f, 5f, true)]
    public void TheGaolLetsOutButNotIn(float asItShuts, float then, bool kills)
    {
        var run = Broken(MeleeDpsA, TfvPart.HellishEarth, 121.4f, 126f,
            [Puts(121.5f, MeleeDpsA, _ => Geometry.Gaol + new Vector2(asItShuts, 0f)), Puts(125f, MeleeDpsA, _ => Geometry.Gaol + new Vector2(then, 0f))]);
        if (kills) AssertKills(run, ActionId.LeavesTheGaol, MeleeDpsA);
        else Assert.That((run.Deaths.Count, run.Failures.Count), Is.EqualTo((0, 0)));
    }

    // However near or far they stand as it takes hold.
    [Test]
    public void TheDrawKillsNobodyItCarries([Values(3f, 6f, 8f, 12f, 15f, 17f)] float from)
        => Broken(MeleeDpsA, TfvPart.HellishEarth, 119.8f, 122.5f, [Puts(119.9f, MeleeDpsA, _ => Geometry.Gaol + new Vector2(0f, from))], passes: true);

    [TestCase(5.7f, false)]
    [TestCase(6.3f, true)]
    public void WhoeverWalksOutOfTheGaolDies(float far, bool leaves)
    {
        var run = Broken(MainTank, TfvPart.HellishEarth, 125f, 126f, [Puts(125.2f, MainTank, _ => Geometry.Gaol + new Vector2(0f, far))]);
        if (leaves) AssertKills(run, ActionId.LeavesTheGaol, MainTank);
        else Assert.That(run.Deaths, Is.Empty);
    }

    [Test]
    public void TheFarthestFromGriefIsTaken([ValueSource(nameof(All))] PartyRole role)
    {
        PartyRole? taken = null;
        Vector2 at = default;
        Broken(role, TfvPart.HellishEarth, 112f, 122f,
        [
            Puts(112.1f, role, role == MainTank ? _ => new(-18f, 13.4f) : _ => new(19.5f, 14.8f)),
            new(121.5f, p => (taken, at) = ((State(p).Fight.Gaol.Taken as ISimPartyMember)?.Role, At(p, role))),
        ]);
        Assert.That(taken, Is.EqualTo(role));
        Assert.That(at, Is.EqualTo(Geometry.Gaol).Using<Vector2>((one, other) => Vector2.Distance(one, other) < 0.2f));
    }

    // Held where they reach none of the two western fonts.
    [Test]
    public void AFontLeftUpCostsEveryone()
    {
        var steps = Enumerable.Range(0, 520).Select(i => new Step(122f + i * 0.1f, p =>
        {
            Stand(p, PhysRangedDps, new(19.4f, 14.4f));
            Stand(p, RegenHealer, new(19.4f, 13.4f));
            Stand(p, MeleeDpsA, new(18.4f, 14.4f));
        })).ToList();
        var run = Broken(MeleeDpsA, TfvPart.HellishEarth, 121.9f, 175.5f, steps, god: true);
        Assert.That(Times(run, "ability", ActionId.HellishTorment).Select(at => at + TfvParts.FightClock(TfvPart.HellishEarth)), Is.EqualTo(new[] { 173.53f }).Within(0.05f));
        Assert.That(run.Failures, Has.Some.EqualTo($"Tank, Healer, Melee, Ranged: {TfvActions.HellishTorment.DeathExplanation}"));
    }

    [TestCase(1.8f, false)]
    [TestCase(2.3f, true)]
    public void AnEmptyLashingsTowerKillsEveryone(float off, bool empty)
    {
        var run = Broken(MainTank, TfvPart.HellishEarth, 129f, 131.2f, [Puts(129.1f, MainTank, _ => Geometry.Gaol + new Vector2(off, 0f))]);
        if (empty) AssertKills(run, ActionId.LashingsFail, All);
        else Assert.That(run.Deaths, Is.Empty);
    }

    [Test]
    public void AnUncoveredLashKillsTheTank()
        => AssertKills(Broken(MainTank, TfvPart.HellishEarth, 129f, 130.4f, [], mitigates: true), ActionId.LashingsFirst, MainTank);

    // Out of the gaol, the third time, anybody can walk into it.
    [Test]
    public void OnlyATankLivesThroughALash()
        => AssertKills(Broken(MeleeDpsA, TfvPart.SecondTowers, 465f, 466.2f, [Puts(465.1f, MeleeDpsA, _ => Geometry.Gaol + new Vector2(1f, 0f))]), ActionId.LashingsFirst, MeleeDpsA);

    // ---- Vengeance and Sin Bearer

    [TestCase(MeleeDpsA, StatusId.Hysteria, "Dark")]
    [TestCase(RegenHealer, StatusId.Petrification, "Light")]
    public void AVengeanceThatRunsOutFailsTheRun(PartyRole player, ushort leaves, string colour)
    {
        var run = Broken(player, TfvPart.Pull, 0.1f, 66.5f, [], god: true);
        List<float> Rows(string kind) => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{leaves}" && run.Seats.GetValueOrDefault(r["actor"], MainTank) == player).Select(Time).ToList();
        Assert.That(Rows("status_gain"), Is.EqualTo(new[] { 60f }).Within(0.1f));
        Assert.That(Rows("status_lose"), Is.EqualTo(new[] { 65f }).Within(0.1f), "and holds nobody for good");
        Assert.That(run.Failures, Has.Some.Contains($"let {colour} Vengeance run out"));
    }

    // It counts as it is stepped into: standing on in a pool renews nothing.
    [Test]
    public void APoolGivesItsColourAsItIsSteppedInto()
    {
        List<(TfvColour?, float)> held = [];
        void Look(ScenarioProbe p) => held.Add((TfvVengeance.ColourOf(p.Member(MeleeDpsA)!), TfvVengeance.Left(p.Member(MeleeDpsA)!)));
        var light = TfvPuddle.LightWest;
        Broken(MeleeDpsA, TfvPart.Pull, 0.5f, 9f,
        [
            Puts(1f, MeleeDpsA, _ => light.At + new Vector2(light.Radius + 0.1f, 0f)), new(2f, Look),
            Puts(3f, MeleeDpsA, _ => light.At + new Vector2(light.Radius - 0.1f, 0f)), new(3.1f, Look), new(6f, Look),
            Puts(7f, MeleeDpsA, _ => new(-14f, 0f)), Puts(7.5f, MeleeDpsA, _ => light.At), new(7.6f, Look),
        ], passes: true);
        Assert.That(held.Select(one => one.Item1), Is.EqualTo(new TfvColour?[] { TfvColour.Dark, TfvColour.Light, TfvColour.Light, TfvColour.Light }));
        Assert.That(held.Select(one => one.Item2), Is.EqualTo(new[] { 58f, 59.9f, 57f, 59.9f }).Within(0.1f));
    }

    [TestCase(3.7f, true)]
    [TestCase(4.3f, false)]
    public void SinBearerPassesToWhoeverIsNear(float far, bool passes)
    {
        var moved = false;
        var passed = 0;
        var starts = TfvParts.FightClock(TfvPart.CrimeAndPunishment);
        var run = Play(TfvPart.CrimeAndPunishment, Random.Shared.Next(), Rolled, MainTank, [new Takeover(240f - starts, null)], 264f - starts, passes: false, probe: p =>
        {
            var crime = State(p).Fight.Crime;
            passed = crime.Passes;
            if (moved || crime.Bearer is null || crime.GoesOff > State(p).Fight.Now + 0.1f) return;
            moved = true;
            Stand(p, MainTank, AsFarFromTheOthers(p, far));
        });
        if (passes) Assert.That((passed, run.Deaths.Count), Is.EqualTo((1, 0)));
        else AssertKills(run, ActionId.SinBigBurst, All);
    }

    // The one it leaves and the one it goes to.
    [Test]
    public void TheSinGoingOffHitsBothOfThem()
    {
        var run = Play(TfvPart.CrimeAndPunishment, Random.Shared.Next(), Rolled, stopAt: 264f - TfvParts.FightClock(TfvPart.CrimeAndPunishment));
        Assert.That(HitBy(run, ActionId.SinExplosion), Has.Count.EqualTo(2 * Times(run, "ability", ActionId.SinExplosion).Count).And.Not.Empty, string.Join(" ", run.Rows.Where(r => r["id"] == $"{ActionId.SinExplosion}").Select(r => string.Join(",", r.Values))));
    }

    private static Vector2 AsFarFromTheOthers(ScenarioProbe p, float far)
    {
        var others = All.Skip(1).Select(role => At(p, role)).ToList();
        for (var x = -19f; x <= 19f; x += 0.1f)
        for (var z = -14f; z <= 14f; z += 0.1f)
            if (MathF.Abs(others.Min(other => Vector2.Distance(other, new(x, z))) - far) < 0.05f) return new(x, z);
        throw new InvalidOperationException("no such spot");
    }

    // The healer's own client cleanses; a healer's seat on a job that can't is cleansed for.
    [TestCase(24, true, true)]
    [TestCase(24, false, false)]
    [TestCase(21, false, true)]
    public void WhoeverTakesTheSinIsCleansedInTime(byte job, bool presses, bool lives)
    {
        var steps = Enumerable.Range(0, 30).Select(i => new Step(249f + i * 0.3f, p =>
        {
            if (presses && All.Select(p.Member).FirstOrDefault(member => member!.HasStatus(StatusId.Doom)) is { } doomed) Press(p, ActionId.Esuna, doomed);
        }));
        var run = Broken(RegenHealer, TfvPart.CrimeAndPunishment, 247.5f, 258f, [new(241f, p => p.Fake.BattleCharas.Player.ClassJob = job), .. steps]);
        var doomed = Given(run, StatusId.Doom);
        Assert.That(doomed, Is.Not.Empty);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains("Doom ran out"))), lives ? Is.Empty : Is.EqualTo(new[] { (doomed[0], true) }));
    }

    // ---- Drain Aether

    // Grief's comes first and the Eater's five seconds after.
    [TestCase(TfvColour.Dark, 320.6f, ActionId.DrainGriefFirst)]
    [TestCase(TfvColour.Light, 325.6f, ActionId.DrainEaterSecondHit)]
    public void ADrainKillsWhoeverHoldsTheOtherColour(TfvColour holds, float at, uint action)
        => AssertKills(Broken(MeleeDpsA, TfvPart.BoundsWithChains, at, at + 1.6f, [new(at + 0.05f, p => State(p).Fight.Vengeance.Give(p.Member(MeleeDpsA)!, holds))]), action, MeleeDpsA);

    // ---- the Flameborn

    // A second in the pool of light while the first one's Fire Resistance Down is on everyone.
    [TestCase(4.5f, true)]
    [TestCase(5.2f, false)]
    public void TwoFlamebornOnTheHeelsOfEachOtherKillEveryone(float apart, bool kills)
    {
        var starts = TfvParts.FightClock(TfvPart.FeveredFlame);
        float? firstAt = null;
        var secondAt = 0f;
        var pushed = false;
        var run = Play(TfvPart.FeveredFlame, Random.Shared.Next(), Rolled, null, [], 390f - starts, passes: false, probe: p =>
        {
            var fight = State(p).Fight;
            if (firstAt is null && fight.Flames.LastBurst > 0f && fight.Flames.LastBurst > 356f) firstAt = fight.Flames.LastBurst;
            if (pushed && secondAt == 0f && fight.Flames.LastBurst > firstAt) secondAt = fight.Flames.LastBurst;
            if (firstAt is not { } first || pushed || fight.Now < first + apart || Next(fight.Flames.Up) is not { } next) return;
            pushed = true;
            next.Enemy.SetPosition(new Placement(TfvPuddle.LightEast.At.OnTheFloor(), 0f));
        });
        Assert.That(secondAt, Is.EqualTo(firstAt + apart).Within(0.2f));
        if (kills) AssertKills(run, ActionId.SelfDestruct, All);
        else Assert.That(run.Deaths.Where(death => death.Time < secondAt - starts + 2.8f).Select(death => (death.Role, death.Time)), Is.Empty);

        // The one the bots would lead in next.
        static TfvFlame? Next(IReadOnlyList<TfvFlame> up) => up.Where(flame => flame.Size == 1)
            .MinBy(flame => TfvPuddle.All.Where(puddle => puddle.Colour == TfvColour.Light).Min(puddle => Vector2.Distance(puddle.At, flame.At)));
    }

    [TestCase(-0.3f, true)]
    [TestCase(0.3f, false)]
    public void TheRingRoundAFlamebornHurtsWhoeverItTouches(float outside, bool touched)
    {
        var run = Broken(RegenHealer, TfvPart.FeveredFlame, 364.4f, 366.4f,
            [Puts(364.5f, RegenHealer, p => { var flame = State(p).Fight.Flames.CameUpAt(new(-17f, 12f))!; return flame.At + new Vector2(flame.Ring + outside, 0f); })]);
        Assert.That(Given(run, StatusId.VulnerabilityUp).Distinct(), touched ? Is.EqualTo(new[] { RegenHealer }) : Is.Empty);
        Assert.That(run.Failures, touched ? Has.All.Contain("touched the ring round a Flameborn") : Is.Empty);
    }

    // It goes on touching whoever stays in it, and leaves it at more and more Vulnerability Up.
    [Test]
    public void ARingGoesOnTouchingAndKillsNobody()
    {
        var run = Broken(RegenHealer, TfvPart.FeveredFlame, 364.4f, 367f,
            [.. Enumerable.Range(0, 25).Select(i => Puts(364.5f + i * 0.1f, RegenHealer, p => State(p).Fight.Flames.CameUpAt(new(-17f, 12f))!.At))]);
        var touches = Times(run, "ability", ActionId.FlameTouch);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(touches, Has.Count.GreaterThanOrEqualTo(4));
        Assert.That(touches.Zip(touches.Skip(1), (one, next) => next - one), Has.All.EqualTo(0.6f).Within(0.05f));
        Assert.That(run.Failures, Has.Count.EqualTo(1).And.All.Contain("touched the ring round a Flameborn"));
    }

    // ---- what isn't a mistake, and what is left behind

    [TestCase(PhysRangedDps, true, true)]
    [TestCase(PhysRangedDps, false, false)]
    [TestCase(MeleeDpsA, false, true)]
    [TestCase(MeleeDpsA, true, false)]
    public void HittingTheBossThatTakesNothingFromYourColourIsSaid(PartyRole player, bool atTheEater, bool said)
    {
        const uint heavyShot = 97;
        var run = Broken(player, TfvPart.Pull, 1f, 4f, [new(2f, p => Press(p, heavyShot, atTheEater ? State(p).Fight.Eater : State(p).Fight.Grief))], passes: true);
        Assert.That(run.Chat.Count(line => line.Contains("takes no damage from")), Is.EqualTo(said ? 1 : 0), string.Join("\n", run.Chat));
    }

    // Under God mode a player that does nothing at all sees the whole fight and is held by none of it at its end.
    [Test]
    public void NothingHoldsAPlayerThatLivesOnUnderGodMode([ValueSource(nameof(All))] PartyRole player)
    {
        List<float> held = [];
        Play(null, Random.Shared.Next(), Rolled, player, [new Takeover(1f, null)], passes: false, god: true, probe: p =>
        {
            var me = p.Member(player)!;
            if (me.MovementLocked || State(p).Fight.Binds.Holds(me)) held.Add(p.Time);
        });
        Assert.That(held, Is.Not.Empty);
        // The longest hold is Spinelash's six seconds.
        var from = held[0];
        for (var i = 1; i < held.Count; i++)
        {
            if (held[i] - held[i - 1] > 0.1f) from = held[i];
            Assert.That(held[i] - from, Is.LessThan(6.5f), $"held from {from:F1}");
        }
        Assert.That(held[^1], Is.LessThan(530f));
    }
}
