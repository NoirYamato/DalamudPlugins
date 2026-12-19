using AnoMech.Scenarios.Top.P5Sigma;

namespace AnoMech.Tests;

[TestFixture]
public class TopP5SigmaLpduAiTests
{
    // LPDU plays Sigma as NA does, so its strat is upstream's under LPDU's name: first, so it is the default and the one
    // Run: Dynamis's Sigma part plays.
    [Test]
    public void TheEuLpduStratComesFirstSoItIsTheDefaultThenUpstreamsStandardAndTuuflessUnderNa()
    {
        var strats = new TopP5SigmaScenario().AiStrats;
        Assert.That(strats.Select(s => (s.GetType(), s.Name, s.Group)), Is.EqualTo(new (Type, string, string?)[]
        {
            (typeof(TopP5SigmaLpduAi), "[LPDU] Light PF", "EU"),
            (typeof(TopP5SigmaAi), "Standard", "NA"),
            (typeof(TopP5SigmaTuuflessAi), "Tuufless (Elemental)", "NA"),
        }));
    }

    [Test]
    public void TheLpduStratIsUpstreamsStrat()
        => Assert.That(typeof(TopP5SigmaLpduAi).BaseType, Is.EqualTo(typeof(TopP5SigmaAi)));
}
