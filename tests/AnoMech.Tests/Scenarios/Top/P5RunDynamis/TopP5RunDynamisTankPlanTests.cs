using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top.P5RunDynamis;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// LPDU's TOP mitigation sheet by the tanks' jobs, main tank first: the invulnerability at each of the four Solar Rays
// ("-" a swap), then the tank each ray's first and second hit go at.
public class TopP5RunDynamisTankPlanTests
{
    [TestCase(JobId.Warrior, JobId.Paladin, "OT - MT -", "OT OT OT MT MT MT MT OT")]
    [TestCase(JobId.DarkKnight, JobId.Paladin, "OT - MT -", "OT OT OT MT MT MT MT OT")]
    [TestCase(JobId.Paladin, JobId.Paladin, "OT - MT -", "OT OT OT MT MT MT MT OT")]
    [TestCase(JobId.Gunbreaker, JobId.Paladin, "OT MT - -", "OT OT MT MT MT OT OT MT")]
    [TestCase(JobId.Paladin, JobId.Warrior, "MT - OT -", "MT MT MT OT OT OT OT MT")]
    [TestCase(JobId.Paladin, JobId.DarkKnight, "MT - OT -", "MT MT MT OT OT OT OT MT")]
    [TestCase(JobId.Paladin, JobId.Gunbreaker, "MT OT - -", "MT MT OT OT OT MT MT OT")]
    [TestCase(JobId.Warrior, JobId.DarkKnight, "- OT MT -", "MT OT OT OT MT MT MT OT")]
    [TestCase(JobId.Warrior, JobId.Gunbreaker, "- OT MT -", "MT OT OT OT MT MT MT OT")]
    [TestCase(JobId.DarkKnight, JobId.Gunbreaker, "- OT MT -", "MT OT OT OT MT MT MT OT")]
    [TestCase(JobId.Warrior, JobId.Warrior, "- OT MT -", "MT OT OT OT MT MT MT OT")]
    [TestCase(JobId.Gunbreaker, JobId.Gunbreaker, "- OT MT -", "MT OT OT OT MT MT MT OT")]
    [TestCase(JobId.DarkKnight, JobId.Warrior, "- MT OT -", "MT OT MT MT OT OT OT MT")]
    [TestCase(JobId.Gunbreaker, JobId.Warrior, "- MT OT -", "MT OT MT MT OT OT OT MT")]
    [TestCase(JobId.Gunbreaker, JobId.DarkKnight, "- MT OT -", "MT OT MT MT OT OT OT MT")]
    public void EachPairOfJobsPlaysTheSheetsRow(JobId mainTank, JobId offTank, string invulnerabilities, string hits)
    {
        var plan = new TopP5RunDynamisTankPlan(mainTank, offTank);
        var rays = Enumerable.Range(0, TopP5RunDynamisTankPlan.Rays).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(string.Join(" ", rays.Select(r => Short(plan.InvulnerableAt(r)))), Is.EqualTo(invulnerabilities));
            Assert.That(string.Join(" ", rays.SelectMany(r => new[] { plan.FirstHitAt(r), plan.SecondHitAt(r) }).Select(s => Short(s))),
                Is.EqualTo(hits));
            Assert.That(plan.StandsIn(MainTank) || plan.StandsIn(OffTank), Is.False);
        });
    }

    // A swap's second hit goes at the other tank; an invulnerability's at the tank that took the first.
    [TestCase(JobId.Warrior, JobId.Paladin)]
    [TestCase(JobId.Paladin, JobId.Gunbreaker)]
    [TestCase(JobId.DarkKnight, JobId.Warrior)]
    public void EachSwapHandsOmegaToTheOtherTank(JobId mainTank, JobId offTank)
    {
        var plan = new TopP5RunDynamisTankPlan(mainTank, offTank);

        for (var ray = 0; ray < TopP5RunDynamisTankPlan.Rays; ray++)
            if (plan.InvulnerableAt(ray) is null)
                Assert.That(plan.SecondHitAt(ray), Is.Not.EqualTo(plan.FirstHitAt(ray)), $"ray {ray + 1}");
            else
                Assert.That(plan.SecondHitAt(ray), Is.EqualTo(plan.FirstHitAt(ray)), $"ray {ray + 1}");
    }

    // A tank seat on a job with no invulnerability plays as its bot's job, a warrior main tank or a paladin off tank.
    [TestCase(JobId.WhiteMage, JobId.Paladin, MainTank, JobId.Warrior, "OT - MT -")]
    [TestCase(JobId.Warrior, JobId.Scholar, OffTank, JobId.Paladin, "OT - MT -")]
    [TestCase(JobId.Gunbreaker, JobId.BlackMage, OffTank, JobId.Paladin, "OT MT - -")]
    public void ATankSeatOnAJobWithNoInvulnerabilityStandsInAsItsBotsJob(JobId mainTank, JobId offTank, PartyRole stoodIn,
        JobId asJob, string invulnerabilities)
    {
        var plan = new TopP5RunDynamisTankPlan(mainTank, offTank);
        var other = stoodIn == MainTank ? OffTank : MainTank;

        Assert.Multiple(() =>
        {
            Assert.That(plan.StandsIn(stoodIn), Is.True);
            Assert.That(plan.StandsIn(other), Is.False);
            Assert.That(plan.JobOf(stoodIn), Is.EqualTo(asJob));
            Assert.That(string.Join(" ", Enumerable.Range(0, TopP5RunDynamisTankPlan.Rays).Select(r => Short(plan.InvulnerableAt(r)))),
                Is.EqualTo(invulnerabilities));
        });
    }

    private static string Short(PartyRole? seat) => seat switch { MainTank => "MT", OffTank => "OT", _ => "-" };
}
