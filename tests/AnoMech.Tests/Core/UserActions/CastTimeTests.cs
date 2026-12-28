using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Tests;

public class CastTimeTests
{
    private const uint Lightspeed = 3606, FallMalefic = 25871, Ascend = 3603, Combust = 16554;
    private const uint Verthunder = 25855, SwiftcastAction = 7561, TriplecastAction = 7421, Despair = 16505, Foul = 7422;
    private const ushort Dualcast = 1249, Swiftcast = 167, Triplecast = 1211;

    [Test]
    public void LightspeedTakesTwoAndAHalfSecondsOffEachCast()
    {
        using var client = new OwnActionsClient(JobId.Astrologian);
        Assert.That(client.AdjustCastTime(ActionType.Action, FallMalefic), Is.Null, "without it the game has its own answer");

        client.Press(Lightspeed);

        Assert.That(client.AdjustCastTime(ActionType.Action, FallMalefic), Is.Zero);
        Assert.That(client.AdjustCastTime(ActionType.Action, Ascend), Is.EqualTo(5500));
        Assert.That(client.AdjustCastTime(ActionType.Action, Combust), Is.Null, "an instant");
    }

    [Test]
    public void LightspeedLastsItsFifteenSecondsThroughEveryCast()
    {
        using var client = new OwnActionsClient(JobId.Astrologian);
        client.Press(Lightspeed);
        for (var cast = 0; cast < 5; cast++)
        {
            client.Tick(2.5f);
            client.Press(FallMalefic);
            Assert.That(client.AdjustCastTime(ActionType.Action, FallMalefic), Is.Zero, $"after {cast + 1} casts");
        }
        client.Tick(3f);

        Assert.That(client.AdjustCastTime(ActionType.Action, FallMalefic), Is.Null);
    }

    [Test]
    public void DualcastMakesTheNextSpellInstantAndIsSpentByIt()
    {
        using var client = new OwnActionsClient(JobId.RedMage);
        client.Player.AddStatus(Dualcast, 15f);
        Assert.That(client.AdjustCastTime(ActionType.Action, Verthunder), Is.Zero);

        client.Press(Verthunder);

        Assert.That(client.Player.HasStatus(Dualcast), Is.False);
        Assert.That(client.AdjustCastTime(ActionType.Action, Verthunder), Is.Null);
    }

    [Test]
    public void SwiftcastMakesARaiseInstantUnderLightspeedToo()
    {
        using var client = new OwnActionsClient(JobId.Astrologian);
        client.Press(Lightspeed);
        client.Press(SwiftcastAction);
        Assert.That(client.AdjustCastTime(ActionType.Action, Ascend), Is.Null, "the client's own answer, an instant");

        client.Press(Ascend);

        Assert.That((client.Player.HasStatus(Swiftcast), client.Player.HasStatus(841)), Is.EqualTo((false, true)));
    }

    [TestCase(Despair, (byte)100, 3)]
    [TestCase(Despair, (byte)90, 2)]
    [TestCase(Foul, (byte)90, 3)]
    [TestCase(Foul, (byte)70, 2)]
    public void ASpellThatIsInstantByItselfSpendsNoTriplecast(uint spell, byte level, int left)
    {
        using var client = new OwnActionsClient(JobId.BlackMage, level);
        client.Press(TriplecastAction);
        client.Press(spell);

        Assert.That(client.Player.FindStatus(Triplecast)?.Stacks, Is.EqualTo(left));
    }
}
