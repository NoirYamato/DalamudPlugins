using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class DsrRewindStateTests
{
    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        PerRole.ForceSeats = false;
        SettingsGrid.YourSeat = () => null;
    }

    [TearDown]
    public void PlaySoloAgain() => PlaySolo();

    // Warrior, Dark Knight, Paladin, Gunbreaker, whichever seat holds them; two of a kind leave it to the main tank.
    [TestCase(JobId.Warrior, JobId.DarkKnight, MainTank)]
    [TestCase(JobId.DarkKnight, JobId.Warrior, OffTank)]
    [TestCase(JobId.Paladin, JobId.DarkKnight, OffTank)]
    [TestCase(JobId.Paladin, JobId.Gunbreaker, MainTank)]
    [TestCase(JobId.Gunbreaker, JobId.Paladin, OffTank)]
    [TestCase(JobId.Gunbreaker, JobId.Warrior, OffTank)]
    [TestCase(JobId.Paladin, JobId.Paladin, MainTank)]
    public void TheListPicksWhoPressesTheLimitBreak(JobId mainTank, JobId offTank, PartyRole presses)
        => Assert.That(State(MeleeDpsA, new(), mainTank, offTank).LimitBreakTank, Is.EqualTo(presses));

    [TestCase(DsrRewindTank.MainTank, CasterDps, MainTank)]
    [TestCase(DsrRewindTank.OffTank, MainTank, OffTank)]
    [TestCase(DsrRewindTank.You, OffTank, OffTank)]
    [TestCase(DsrRewindTank.You, MainTank, MainTank)]
    [TestCase(DsrRewindTank.You, CasterDps, OffTank)]
    public void APickGoesBeforeTheList(DsrRewindTank pick, PartyRole you, PartyRole presses)
        => Assert.That(State(you, new() { LimitBreak = pick }, JobId.Paladin, JobId.Warrior).LimitBreakTank, Is.EqualTo(presses));

    [Test]
    public void OnlyATankCanPickItself()
    {
        var picked = new DsrRewindStateOverrides { LimitBreak = DsrRewindTank.You };
        SettingsGrid.YourSeat = () => CasterDps;
        var asACaster = picked.Validate().Problems;
        SettingsGrid.YourSeat = () => OffTank;
        var asATank = picked.Validate().Problems;
        PerRole.ForceSeats = true;
        var withOthers = picked.Validate().Problems;

        Assert.Multiple(() =>
        {
            Assert.That(asACaster.Single(), Does.Contain("Only a tank's").And.Contain("R2"));
            Assert.That(asATank, Is.Empty);
            Assert.That(withOthers.Single(), Does.Contain("name the tank"));
            Assert.That(new DsrRewindStateOverrides { LimitBreak = DsrRewindTank.OffTank, GroupOneBaits = DsrRewindSide.West }.Validate().Problems, Is.Empty);
        });
    }

    [Test]
    public void NothingPickedPlaysTheWholeIntermissionWithGroupOneEast()
    {
        var state = State(MainTank, new());
        Assert.That((state.StartsWith, state.StartsAt, state.GroupOneBaits), Is.EqualTo((DsrRewindPart.PlanarPrison, 13f, DsrRewindSide.East)));
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new DsrRewindStateOverrides { StartFrom = DsrRewindPart.Spear, LimitBreak = DsrRewindTank.OffTank, GroupOneBaits = DsrRewindSide.West };
        var back = JsonSerializer.Deserialize<DsrRewindStateOverrides>(JsonSerializer.Serialize(overrides))!;
        var none = JsonSerializer.Deserialize<DsrRewindStateOverrides>(JsonSerializer.Serialize(new DsrRewindStateOverrides()))!;

        Assert.Multiple(() =>
        {
            Assert.That((back.StartFrom, back.LimitBreak, back.GroupOneBaits),
                Is.EqualTo(((DsrRewindPart?)DsrRewindPart.Spear, (DsrRewindTank?)DsrRewindTank.OffTank, (DsrRewindSide?)DsrRewindSide.West)));
            Assert.That((none.StartFrom, none.LimitBreak, none.GroupOneBaits), Is.EqualTo(((DsrRewindPart?)null, (DsrRewindTank?)null, (DsrRewindSide?)null)));
        });
    }

    // Haurchefant's shown health: whole as the spear lands, over half until Pure of Heart and under half after it.
    [Test]
    public void HaurchefantsShownHealthFallsBelowHalfOnlyAtPureOfHeart()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DsrRewindScenario.HaurchefantsShare(28f), Is.EqualTo(1f));
            for (var at = 28f; at < 54.4f; at += 0.2f) Assert.That(DsrRewindScenario.HaurchefantsShare(at), Is.InRange(0.65f, 1f), $"at {at}");
            for (var at = 54.6f; at < 66f; at += 0.2f) Assert.That(DsrRewindScenario.HaurchefantsShare(at), Is.InRange(0.35f, 0.5f), $"at {at}");
            Assert.That(DsrRewindScenario.HaurchefantsShare(80f), Is.EqualTo(0.62f));
        });
    }

    private static DsrRewindState State(PartyRole you, DsrRewindStateOverrides overrides, JobId mainTank = JobId.Warrior, JobId offTank = JobId.Paladin)
        => new(you, tank => (uint)(tank == MainTank ? mainTank : offTank), overrides);
}
