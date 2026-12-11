using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class UcobP4TwintaniaNaelStateTests
{
    private static readonly IEnumerable<int> Seeds = Enumerable.Range(0, 200);

    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    [Test]
    public void TheSecondQuoteAlwaysOpensWithTheOtherMove()
    {
        var firsts = new HashSet<UcobP4Quote>();
        var seconds = new HashSet<UcobP4Quote>();
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), new UcobP4TwintaniaNaelStateOverrides(), MainTank);
            Assert.That(UcobP4TwintaniaNaelStateOverrides.OpensWithDynamo(state.Quotes[1]),
                Is.Not.EqualTo(UcobP4TwintaniaNaelStateOverrides.OpensWithDynamo(state.Quotes[0])), $"seed {seed}");
            firsts.Add(state.Quotes[0]);
            seconds.Add(state.Quotes[1]);
        }
        Assert.That(firsts, Has.Count.EqualTo(4));
        Assert.That(seconds, Has.Count.EqualTo(4));
    }

    // A second quote set alone leaves the first to roll among the other kind.
    [Test]
    public void TheSecondQuoteSetAloneRollsTheFirstAmongTheOtherKind()
    {
        var overrides = new UcobP4TwintaniaNaelStateOverrides { Quote2 = UcobP4Quote.DynamoChariotDive };
        var firsts = new HashSet<UcobP4Quote>();
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), overrides, MainTank);
            Assert.That(state.Quotes[1], Is.EqualTo(UcobP4Quote.DynamoChariotDive), $"seed {seed}");
            firsts.Add(state.Quotes[0]);
        }
        Assert.That(firsts, Is.EquivalentTo(new[] { UcobP4Quote.ChariotBeamDive, UcobP4Quote.ChariotDiveBeam }));
    }

    [Test]
    public void BothQuotesOpeningAlikeIsAConflict()
    {
        var overrides = new UcobP4TwintaniaNaelStateOverrides { Quote1 = UcobP4Quote.ChariotBeamDive, Quote2 = UcobP4Quote.ChariotDiveBeam };
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        overrides.Quote2 = UcobP4Quote.DynamoDiveBeam;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    // Each quote is her own NpcYell line, naming its three moves in order.
    [Test]
    public void EachQuoteHasItsOwnLineAndMoves()
    {
        var quotes = Enum.GetValues<UcobP4Quote>();
        Assert.That(quotes.Select(UcobP4TwintaniaNaelState.Yell), Is.EqualTo(new[] { 0x1968u, 0x1969u, 0x196Au, 0x196Bu }));
        Assert.That(quotes.Select(quote => UcobP4TwintaniaNaelState.Moves(quote)[0] == UcobQuoteMove.Dynamo),
            Is.EqualTo(quotes.Select(UcobP4TwintaniaNaelStateOverrides.OpensWithDynamo)));
        Assert.That(quotes.Select(quote => UcobP4TwintaniaNaelState.Moves(quote).Distinct().Count()), Has.All.EqualTo(3));
    }

    [Test]
    public void GenerateMarksThreeOfTheFourDps()
    {
        var left = new HashSet<PartyRole>();
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), new UcobP4TwintaniaNaelStateOverrides(), MainTank);
            foreach (var marked in state.Hatches)
            {
                Assert.That(marked, Has.Count.EqualTo(UcobP4TwintaniaNaelState.HatchesPerGenerate), $"seed {seed}");
                Assert.That(marked, Is.Unique.And.SubsetOf(UcobP4TwintaniaNaelState.Dps), $"seed {seed}");
                left.Add(UcobP4TwintaniaNaelState.Dps.Except(marked).Single());
            }
            Assert.That(state.Twisters.Select(set => set.Distinct().Count()), Has.All.EqualTo(UcobP4TwintaniaNaelState.TwistersPerSet), $"seed {seed}");
        }
        Assert.That(left, Is.EquivalentTo(UcobP4TwintaniaNaelState.Dps));
    }

    [Test]
    public void YourHatchPickMarksYouOrPassesYouBy()
    {
        var overrides = new UcobP4TwintaniaNaelStateOverrides();
        overrides.Hatch1.Mine = UcobP4Hatch.NoHatch;
        overrides.Hatch2.Mine = UcobP4Hatch.Hatch;
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), overrides, CasterDps);
            Assert.That(state.Hatches[0], Does.Not.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.Hatches[1], Does.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.Hatches.Select(set => set.Count), Has.All.EqualTo(UcobP4TwintaniaNaelState.HatchesPerGenerate), $"seed {seed}");
        }
    }

    // A tank or healer is never marked, whatever its row says.
    [Test]
    public void ANonDpsHatchPickIsIgnored()
    {
        var overrides = new UcobP4TwintaniaNaelStateOverrides();
        overrides.Hatch1.Mine = UcobP4Hatch.Hatch;
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), overrides, RegenHealer);
            Assert.That(state.Hatches[0], Is.SubsetOf(UcobP4TwintaniaNaelState.Dps), $"seed {seed}");
        }
    }

    [Test]
    public void EverySeatPickIsDealt()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP4TwintaniaNaelStateOverrides();
        overrides.Hatch1[MeleeDpsA] = UcobP4Hatch.NoHatch;
        overrides.Hatch2[PhysRangedDps] = UcobP4Hatch.Hatch;
        overrides.Hatch2[CasterDps] = UcobP4Hatch.Hatch;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        foreach (var seed in Seeds)
        {
            var state = new UcobP4TwintaniaNaelState(new Rng(seed), overrides, MainTank);
            Assert.That(state.Hatches[0], Is.EquivalentTo(new[] { MeleeDpsB, PhysRangedDps, CasterDps }), $"seed {seed}");
            Assert.That(state.Hatches[1], Does.Contain(PhysRangedDps).And.Contain(CasterDps), $"seed {seed}");
        }
    }

    [Test]
    public void ClashingSeatPicksAreConflicts()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP4TwintaniaNaelStateOverrides();
        overrides.Hatch1[MainTank] = UcobP4Hatch.Hatch;
        foreach (var seat in UcobP4TwintaniaNaelState.Dps) overrides.Hatch1[seat] = UcobP4Hatch.Hatch;
        overrides.Hatch2[MeleeDpsA] = UcobP4Hatch.NoHatch;
        overrides.Hatch2[CasterDps] = UcobP4Hatch.NoHatch;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(3));
    }

    // Solo the player's row can't clash with itself.
    [Test]
    public void SoloPicksAreNeverConflicts()
    {
        var overrides = new UcobP4TwintaniaNaelStateOverrides();
        overrides.Hatch1.Mine = UcobP4Hatch.Hatch;
        overrides.Hatch2.Mine = UcobP4Hatch.NoHatch;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    [TestCase(MeleeDpsA, MeleeDpsB, PhysRangedDps, MeleeDpsA, WaymarkSlot.A)]
    [TestCase(MeleeDpsA, MeleeDpsB, CasterDps, CasterDps, WaymarkSlot.C)]
    [TestCase(MeleeDpsB, PhysRangedDps, CasterDps, CasterDps, WaymarkSlot.A)]
    [TestCase(MeleeDpsA, PhysRangedDps, CasterDps, CasterDps, WaymarkSlot.B)]
    public void TheCasterTakesWhicheverNeurolinkIsLeft(PartyRole a, PartyRole b, PartyRole c, PartyRole seat, WaymarkSlot link)
        => Assert.That(UcobP4TwintaniaNaelState.LinkFor([a, b, c], seat), Is.EqualTo(link));
}
