using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// A tank buster shared round one point, judged on a bare world: everyone placed at 0.5, statuses put on at 1.0, a hit
// judged round (0, 0) at each of `hits`, each with a Verdicts of its own dealt at once. Everyone the test does not place
// waits 18 y off.
public class TeaTankShareTests
{
    private const string NonTank = "the rule's non-tank reason";
    private const string TooFew = "the rule's too-few reason";
    private const string Short = "the rule's mitigation reason";

    // P2's Double Rocket Punch, a physical hit.
    private static readonly TeaTankShareRule Punch = new(TeaP2Constants.P2ActionId.DoubleRocketPunch, 3f, 2, 0.2f, NonTank, TooFew, Short);

    // Ordained Capital Punishment's hit, a magic one, three of them 1.1 s apart.
    private const uint CapitalPunishmentHit = 18579;
    private static readonly TeaTankShareRule CapitalPunishment = new(CapitalPunishmentHit, 4f, 2, 0.2f, NonTank, TooFew, Short);
    private static readonly float[] ThreeHits = [1.5f, 2.6f, 3.7f];

    private const ushort Rampart = 1191, TheBlackestNight = 1178;

    [Test]
    public void BothTanksInItLive()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)));

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.InIt.Single(), Is.EqualTo(new[] { MainTank, OffTank }));
    }

    [Test]
    public void ATankAloneInItDiesOfTooFew()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f)));

        AssertDied(share.Run, (MainTank, TooFew));
    }

    // P4's Capital Punishment: with no TooFew a tank alone in it lives, a non-tank beside it still dies, and a human tank
    // short of its mitigation still dies.
    [Test]
    public void WithNoTooFewATankAloneInItLives()
    {
        var alone = CapitalPunishment with { Needs = 0, TooFew = null };

        var share = Shared(alone, Spots((MainTank, 0f, 0f)));
        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.InIt.Single(), Is.EqualTo(new[] { MainTank }));

        AssertDied(Shared(alone, Spots((MainTank, 0f, 0f), (MeleeDpsA, 1f, 0f))).Run, (MeleeDpsA, NonTank));
        AssertDied(Shared(alone, Spots((MainTank, 0f, 0f)), Human(JobId.Warrior)).Run, (MainTank, Short));
    }

    [Test]
    public void ANonTankInItDiesOfNonTankAndCountsTowardTheTwo()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (MeleeDpsA, 1f, 0f)));

        AssertDied(share.Run, (MeleeDpsA, NonTank));
    }

    [Test]
    public void AnInvulnerableTankCountsAndLives()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior),
            statuses: [(OffTank, P1StatusId.Holmgang)]);

        AssertDied(share.Run, (MainTank, Short));
    }

    [Test]
    public void AnInvulnerableTankAloneLives()
    {
        var share = Shared(Punch, Spots((OffTank, 0f, 0f)), statuses: [(OffTank, P1StatusId.Holmgang)]);

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.InIt.Single(), Is.EqualTo(new[] { OffTank }));
    }

    [Test]
    public void AHumanTankShortOfMitigationDies()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior));

        AssertDied(share.Run, (MainTank, Short));
    }

    [Test]
    public void RampartIsEnough()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior), statuses: [(MainTank, Rampart)]);

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void TheBlackestNightIsEnoughAndIsSpent()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.DarkKnight), statuses: [(MainTank, TheBlackestNight)]);

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.ShieldLeft.Single(), Is.False);
    }

    [Test]
    public void AShieldIsNotSpentOnAMemberThatDiesOfTooFew()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f)), Human(JobId.DarkKnight), statuses: [(MainTank, TheBlackestNight)]);

        AssertDied(share.Run, (MainTank, TooFew));
        Assert.That(share.ShieldLeft.Single(), Is.True);
    }

    [Test]
    public void ABotTankIsNotAskedForMitigation()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.WhiteMage, RegenHealer));

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void TheDebugDrivenSeatIsNotAsked()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior, options: options => options with { HumanPlayer = false }));

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void AHumanOnAnotherJobIsNotAsked()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.WhiteMage));

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void NothingIsAskedWithTheSettingOff()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)),
            Human(JobId.Warrior, options: options => options with { Configure = config => config.EnableTankMitigation = false }));

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void NothingIsAskedWithTheModuleOff()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior, options: options => options with { UserActionsEnabled = false }));

        Assert.That(share.Run.Passed, share.Run.ToString);
    }

    [Test]
    public void OneOutsideTheReachIsNotInIt()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (OffTank, 2.9f, 0f), (MeleeDpsA, 0f, 3.1f)));

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.InIt.Single(), Is.EqualTo(new[] { MainTank, OffTank }));
    }

    [Test]
    public void ItReturnsWhoWasInItInThePartysOrder()
    {
        var share = Shared(Punch, Spots((CasterDps, 0f, 0f), (MeleeDpsA, 1f, 0f), (OffTank, -1f, 0f), (MainTank, 0f, 1f), (RegenHealer, 0f, -1f)),
            new Setup(new TimelineRunOptions { Phase = TeaZone.P2, GodMode = true }));

        Assert.That(share.InIt.Single(), Is.EqualTo(new[] { MainTank, OffTank, RegenHealer, MeleeDpsA, CasterDps }));
    }

    [Test]
    public void EachDeathIsDealtAsTheRulesAction()
    {
        var share = Shared(Punch, Spots((MainTank, 0f, 0f), (MeleeDpsA, 1f, 0f)));

        Assert.That(share.Run.Deaths.Single().ActionId, Is.EqualTo(TeaP2Constants.P2ActionId.DoubleRocketPunch), share.Run.ToString);
        Assert.That(share.Run.Deaths.Single().Cause, Does.Contain(NonTank));
    }

    // -- A buster of three hits, asked once per hit --

    [Test]
    public void AShieldCarriesTheFirstOfThreeHitsAlone()
    {
        var share = Shared(CapitalPunishment, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.DarkKnight),
            statuses: [(MainTank, TheBlackestNight)], hits: ThreeHits);

        AssertDied(share.Run, (MainTank, Short), (OffTank, TooFew));
        Assert.That(share.Run.Deaths.Single(death => death.Role == MainTank).Time, Is.EqualTo(ThreeHits[1]).Within(TimelineRun.FrameLate), "the main tank at the second hit");
        Assert.That(share.ShieldLeft[0], Is.False, "spent at the first hit");
        Assert.That(share.InIt[2], Is.EqualTo(new[] { OffTank }), "the third hit does not ask a dead main tank, and finds the off tank alone");
    }

    [Test]
    public void RampartCarriesAllThreeHits()
    {
        var share = Shared(CapitalPunishment, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.Warrior),
            statuses: [(MainTank, Rampart)], hits: ThreeHits);

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.InIt, Has.Count.EqualTo(3).And.All.EqualTo(new[] { MainTank, OffTank }));
        Assert.That(share.RampartLeft, Is.EqualTo(new[] { true, true, true }));
    }

    [Test]
    public void TheBlackestNightWithRampartCarriesAllThree()
    {
        var share = Shared(CapitalPunishment, Spots((MainTank, 0f, 0f), (OffTank, 1f, 0f)), Human(JobId.DarkKnight),
            statuses: [(MainTank, Rampart), (MainTank, TheBlackestNight)], hits: ThreeHits);

        Assert.That(share.Run.Passed, share.Run.ToString);
        Assert.That(share.ShieldLeft, Is.EqualTo(new[] { false, false, false }));
    }

    private sealed record Share(TimelineRunResult Run, List<PartyRole[]> InIt, List<bool> ShieldLeft, List<bool> RampartLeft);

    private static Dictionary<PartyRole, Vector2> Spots(params (PartyRole Role, float X, float Z)[] spots)
        => spots.ToDictionary(spot => spot.Role, spot => new Vector2(spot.X, spot.Z));

    // A human in `seat` on `job`, both "Require tank mitigation" and "Resolve your own actions" on.
    // `options` changes one of them.
    private static Setup Human(JobId job, PartyRole seat = MainTank, Func<TimelineRunOptions, TimelineRunOptions>? options = null)
        => new((options ?? (same => same))(new TimelineRunOptions
        {
            Phase = TeaZone.P2, PlayerRole = seat, HumanPlayer = true, UserActionsEnabled = true,
            Configure = config => config.EnableTankMitigation = true,
        }), job);

    private sealed record Setup(TimelineRunOptions Options, JobId? Job = null);

    private static Share Shared(TeaTankShareRule rule, Dictionary<PartyRole, Vector2> spots, Setup? setup = null,
        (PartyRole Role, ushort Status)[]? statuses = null, float[]? hits = null)
    {
        setup ??= new Setup(new TimelineRunOptions { Phase = TeaZone.P2 });
        var share = new Share(null!, [], [], []);
        var run = TimelineRun.Execute(world =>
        {
            if (setup.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f)));
                TimelineRun.Place(world, spots);
            });
            world.Events.Add(1f, () =>
            {
                foreach (var (role, status) in statuses ?? []) world.Party.Get(role)!.AddStatus(status, 20f);
            });
            foreach (var hit in hits ?? [1.5f])
                world.Events.Add(hit, () =>
                {
                    var verdicts = new Verdicts();
                    var inIt = TeaTankShare.Judge(rule, Vector3.Zero, world.Party, verdicts);
                    share.InIt.Add(inIt.Select(member => PerRole.All.First(role => world.Party.Get(role) == member)).ToArray());
                    share.ShieldLeft.Add(world.Party.Get(MainTank)!.HasStatus(TheBlackestNight));
                    share.RampartLeft.Add(world.Party.Get(MainTank)!.HasStatus(Rampart));
                    verdicts.Deal();
                });
        }, setup.Options);
        return share with { Run = run };
    }

    private static void AssertDied(TimelineRunResult run, params (PartyRole Role, string Reason)[] deaths)
    {
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(deaths.Select(death => death.Role)), run.ToString);
        foreach (var (role, reason) in deaths)
            Assert.That(run.Deaths.Single(death => death.Role == role).Cause, Does.Contain(reason), run.ToString);
    }
}
