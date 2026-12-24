using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.ZelessGah;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the party finder strat sends its bots, beyond what a clean run shows.
public class AssZelessGahPartyFinderAiTests
{
    private static readonly float Starts = AssZelessGahParts.FightClock(AssZelessGahPart.FirstBrand);

    // Tank and melee stand in front of each other, and healer and ranged, but where he jumped on both of a pair.
    [TestCase(MainTank, MeleeDpsA, RegenHealer, PhysRangedDps)]
    [TestCase(RegenHealer, PhysRangedDps, MainTank, MeleeDpsA)]
    [TestCase(MeleeDpsA, RegenHealer, MainTank, PhysRangedDps)]
    [TestCase(MainTank, PhysRangedDps, MeleeDpsA, RegenHealer)]
    [TestCase(MainTank, RegenHealer, MeleeDpsA, PhysRangedDps)]
    [TestCase(PhysRangedDps, MeleeDpsA, RegenHealer, MainTank)]
    public void EachStandsInFrontOfItsPartner(PartyRole first, PartyRole second, PartyRole frontOfFirst, PartyRole frontOfSecond)
    {
        Dictionary<PartyRole, Vector2> stood = [];
        AssZelessGahScenarioTests.Play(AssZelessGahPart.FirstBrand, Random.Shared.Next(), o => (o.FirstStrikes[first], o.FirstStrikes[second]) = (AssStrike.First, AssStrike.Second),
            stopAt: 56.5f - Starts, probe: p => { if (p.Crossed(56.4f - Starts)) stood = FromHim(p); });

        Assert.Multiple(() =>
        {
            foreach (var (struck, front) in new[] { (first, frontOfFirst), (second, frontOfSecond) })
            {
                Assert.That(stood[front].Length(), Is.LessThan(stood[struck].Length() - 1f), $"{front} nearer him than {struck}");
                Assert.That(Vector2.Dot(Vector2.Normalize(stood[front]), Vector2.Normalize(stood[struck])), Is.GreaterThan(0.99f), $"{front} on {struck}'s line");
            }
        });
    }

    // The healer stands in front of the ranged with its back to the wall behind him.
    [Test]
    public void WhoeverHidesBehindAHumanStaysOnTheFloor()
    {
        var hid = Vector2.Zero;
        var human = Vector2.Zero;
        AssZelessGahScenarioTests.Play(AssZelessGahPart.FirstBrand, Random.Shared.Next(), o => (o.FirstStrikes[MainTank], o.FirstStrikes[PhysRangedDps]) = (AssStrike.First, AssStrike.Second),
            RegenHealer, [new Takeover(50f - Starts, null)], stopAt: 60f - Starts, probe: p =>
            {
                if (p.Crossed(50.1f - Starts))
                {
                    var him = AssZelessGahScenarioTests.State(p).ZelessGah!.Position.Flat();
                    human = him + new Vector2(0f, MathF.Sign(him.Y) * (19f - MathF.Abs(him.Y)));
                    p.Member(RegenHealer)!.SetPosition(new Placement(human.OnTheFloor(), 0f));
                }
                if (p.Crossed(58.6f - Starts)) hid = p.Member(PhysRangedDps)!.Position.Flat();
            });

        Assert.That(MathF.Abs(hid.Y), Is.InRange(MathF.Abs(human.Y) + 0.2f, 19.9f), $"hid at {hid} behind {human}");
    }

    // Whichever side he comes to the middle from.
    [Test]
    public void ThePartyStandsAcrossHimFromTheTankAtTheFirstFracture([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        => AssZelessGahScenarioTests.Play(AssZelessGahPart.FirstBrand, seed, stopAt: 69f - Starts, probe: p =>
        {
            if (!p.Crossed(68.4f - Starts)) return;
            var stood = FromHim(p);
            foreach (var role in new[] { RegenHealer, MeleeDpsA, PhysRangedDps })
                Assert.That(Vector2.Dot(Vector2.Normalize(stood[role]), Vector2.Normalize(stood[MainTank])), Is.LessThan(-0.7f), $"{role} from the tank");
        });

    private static Dictionary<PartyRole, Vector2> FromHim(ScenarioProbe p)
    {
        var him = AssZelessGahScenarioTests.State(p).ZelessGah!.Position.Flat();
        return AssZelessGahScenarioTests.All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat() - him);
    }
}
