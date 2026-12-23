using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using AnoMech.Scenarios.Fru.P2Usurper;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// Light Rampant's chains link its six unmarked players from where they stand as they go on, each to the nearest one
// not yet linked and the last back to the first. In the party's own line-up that is the order round the Usurper.
public class FruP2UsurperChainTests
{
    private const float ChainsGoOnAt = 133.60f;
    // Clockwise round her hitbox from north.
    private static readonly PartyRole[] LineUp =
        [MainTank, OffTank, MeleeDpsB, MeleeDpsA, CasterDps, PhysRangedDps, RegenHealer, ShieldHealer];

    private static IEnumerable<PartyRole[]> Baiters()
        => PerRole.All.SelectMany((a, i) => PerRole.All.Skip(i + 1).Select(b => new[] { a, b }));

    [Test]
    public void TheLineUpChainsEachToItsNeighbours()
        => Assert.Multiple(() =>
        {
            foreach (var hammers in Baiters())
                Assert.That(Chains(hammers), Is.EquivalentTo(Loop(LineUp.Except(hammers).ToArray())), string.Join("+", hammers));
        });

    [TestCase(MainTank, CasterDps)]
    [TestCase(ShieldHealer, OffTank)]
    public void ChainsBelongToThePlacesHeldAsTheyGoOn(PartyRole a, PartyRole b)
    {
        PartyRole[] hammers = [PhysRangedDps, MeleeDpsB];
        var lineUp = LineUp.Except(hammers).ToArray();
        var swapped = lineUp.Select(role => role == a ? b : role == b ? a : role).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(Chains(hammers, Swap(a, b, ChainsGoOnAt - 0.1f)), Is.EquivalentTo(Loop(swapped)), "swapped just before");
            Assert.That(Chains(hammers, Swap(a, b, ChainsGoOnAt + 0.1f)), Is.EquivalentTo(Loop(lineUp)), "swapped just after");
        });
    }

    private static float RunTime(float at) => at - FruP2UsurperParts.FightClock(FruP2UsurperPart.LightRampant);

    private static Action<ScenarioProbe> Swap(PartyRole a, PartyRole b, float at) => p =>
    {
        if (!p.Crossed(RunTime(at)) || p.Member(a) is not { } first || p.Member(b) is not { } second) return;
        var (spotA, spotB) = (first.Position, second.Position);
        first.StopMoving();
        second.StopMoving();
        first.SetPosition(spotB);
        second.SetPosition(spotA);
    };

    // The chains on the field just after they go on, each as the two players it joins.
    private static List<(PartyRole, PartyRole)> Chains(PartyRole[] hammers, Action<ScenarioProbe>? probe = null)
    {
        List<(PartyRole, PartyRole)>? chains = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = PerRole.All.Except(hammers).Last(),
            StopAt = RunTime(ChainsGoOnAt + 0.2f),
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (FruP2UsurperStateOverrides)o;
                overrides.StartFrom = FruP2UsurperPart.LightRampant;
                foreach (var role in PerRole.All)
                    overrides.Duty[role] = hammers.Contains(role) ? LightRampantDuty.Bait : LightRampantDuty.Tether;
            },
            Probe = p =>
            {
                probe?.Invoke(p);
                if (p.Crossed(RunTime(ChainsGoOnAt + 0.15f)))
                    chains = p.World.Children.OfType<SimTether>()
                        .Where(t => t.IsActive && t.TetherId == TetherId.ChainsOfEverlastingLight)
                        .Select(t => Link(((ISimPartyMember)t.A!).Role, ((ISimPartyMember)t.B!).Role))
                        .ToList();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(chains, Is.Not.Null, "no chains read");
        return chains!;
    }

    private static (PartyRole, PartyRole) Link(PartyRole a, PartyRole b) => a < b ? (a, b) : (b, a);

    private static List<(PartyRole, PartyRole)> Loop(PartyRole[] order)
        => order.Select((role, i) => Link(role, order[(i + 1) % order.Length])).ToList();
}
