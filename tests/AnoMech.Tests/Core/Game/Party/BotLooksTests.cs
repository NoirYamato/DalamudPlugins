using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The bodies the party's doppels are dealt: eight races, each as the character creator could have made it, the same through
// a stay and on every client of a lobby.
public class BotLooksTests
{
    private const int Deals = 400;

    // Customize bytes.
    private const int Race = 0, Sex = 1, BodyType = 2, Height = 3, Tribe = 4, Face = 5, Hairstyle = 6, Highlights = 7, SkinColor = 8,
        RightEyeColor = 9, HairColor = 10, HighlightsColor = 11, Features = 12, TattooColor = 13, Eyebrows = 14, LeftEyeColor = 15, EyeShape = 16,
        Nose = 17, Jaw = 18, Mouth = 19, LipColorOrFur = 20, MuscleOrTail = 21, TailOrEars = 22, Bust = 23, FacePaint = 24;

    private FakeGame fake = null!;

    [SetUp]
    public void InstallTheFakes() => fake = FakeGame.Install();

    [Test]
    public void EveryDealIsEightRacesNobodyShares()
    {
        foreach (var party in Parties())
            Assert.That(party.Select(look => (int)look[Race]), Is.EquivalentTo(Enumerable.Range(1, 8)));
    }

    [Test]
    public void EveryTribeAndSexComesUp()
        => Assert.That(Parties().SelectMany(party => party).Select(look => (look[Race], look[Tribe], look[Sex])).Distinct().Count(), Is.EqualTo(32));

    [Test]
    public void EveryLookIsOneTheCreatorOffers()
    {
        foreach (var look in Parties().SelectMany(party => party))
        {
            var creator = Creator(look);
            var named = string.Join(" ", look);
            Assert.That(look, Has.Length.EqualTo(26));
            Assert.That(look[BodyType], Is.EqualTo(1), named);
            Assert.That(look[Hairstyle], Is.AnyOf([.. Hairstyles(creator)]), named);
            foreach (var part in new[] { Face, Eyebrows, EyeShape, Nose, Jaw, Mouth, TailOrEars })
                Assert.That(look[part], Is.AnyOf([.. Listed(creator, part)]), $"byte {part} of {named}");
            foreach (var color in new[] { SkinColor, RightEyeColor, HairColor, HighlightsColor, TattooColor })
                Assert.That(look[color], Is.LessThan(192), $"byte {color} of {named}");
            foreach (var slider in new[] { Height, MuscleOrTail, Bust })
                Assert.That(look[slider], Is.LessThanOrEqualTo(100), $"byte {slider} of {named}");
            Assert.That(look[LeftEyeColor], Is.EqualTo(look[RightEyeColor]), named);
            Assert.That(look[Features], Is.LessThan(1 << 7), named);
            Assert.That(look[Highlights], Is.AnyOf((byte)0, (byte)0x80), named);
            Assert.That(look[FacePaint], Is.Zero, named);
        }
    }

    [Test]
    public void EveryFeatureOfAFaceComesUp()
        => Assert.That(Parties().SelectMany(party => party).Aggregate(0, (seen, look) => seen | look[Features]), Is.EqualTo(0x7F));

    // A Hrothgar's faces are 5 to 8, and what is a lip colour on anyone else is the pattern of its fur.
    [Test]
    public void AHrothgarHasAHrothgarsFaceAndFur()
    {
        var hrothgar = Parties().SelectMany(party => party).Where(look => look[Race] == 7).ToList();
        Assert.That(hrothgar.Select(look => (int)look[Face]).Distinct(), Is.EquivalentTo(new[] { 5, 6, 7, 8 }));
        Assert.That(hrothgar.Select(look => (int)look[LipColorOrFur]).Distinct(), Is.EquivalentTo(new[] { 1, 2, 3, 4, 5 }));
    }

    [Test]
    public void ASeedDealsOnePartyAndAnotherSeedAnother()
    {
        var party = BotLooks.Deal(5);
        Assert.That(BotLooks.Deal(5), Is.EqualTo(party));
        Assert.That(BotLooks.Deal(6), Is.Not.EqualTo(party));
    }

    // Over a stay's runs, and as the player moves to another seat: the seat they took back in between has its face again.
    [Test]
    public void ASeatKeepsItsFaceThroughAStay()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.LooksSeed = 11;
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        var first = Bodies(run.Game);

        run.Fake.LooksSeed = 12;
        Again(OffTank);
        var second = Bodies(run.Game);
        Again(MainTank);

        var dealt = BotLooks.Deal(11);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(PerRole.All.Where(role => role != MainTank).ToDictionary(role => role, role => dealt[(int)role])));
            Assert.That(second, Is.EqualTo(PerRole.All.Where(role => role != OffTank).ToDictionary(role => role, role => dealt[(int)role])));
            Assert.That(Bodies(run.Game), Is.EqualTo(first));
        });

        void Again(PartyRole seat)
        {
            var before = run.Started.Count;
            run.Game.StartScenario(run.Params(seat));
            run.Until(() => run.Started.Count > before && run.Game.Status == SessionStatus.Succeeded);
        }
    }

    [Test]
    public void ANewStayBringsANewParty()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.LooksSeed = 11;
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        var first = Bodies(run.Game);

        run.Game.LeaveNow();
        run.Fake.LooksSeed = 12;
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Started.Count == 2 && run.Game.Status == SessionStatus.Succeeded);

        Assert.That(Bodies(run.Game), Is.Not.EqualTo(first));
        Assert.That(Bodies(run.Game)[OffTank], Is.EqualTo(BotLooks.Deal(12)[(int)OffTank]));
    }

    // Each client deals its own doppels' looks, on a seed of its own but for what the lobby shares.
    [Test]
    public void EveryClientOfALobbySeesTheSameParty()
    {
        var seed = 20;
        var run = MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), 0, 1, new PlayerSeat(MeleeDpsA), [new PlayerSeat(CasterDps)],
            immortal: true, configure: _ => BotLooks.NextSeed = () => seed++);
        Assert.That(run.Failure, Is.Null);

        var (host, peer) = (Bodies(run.Host.Game), Bodies(run.Peers[0].Game));
        var bots = PerRole.All.Except([MeleeDpsA, CasterDps]).ToList();
        Assert.That(bots.Select(role => host[role]), Has.None.Null);
        Assert.That(bots.Select(role => peer[role]), Is.EqualTo(bots.Select(role => host[role])));
    }

    private static Dictionary<PartyRole, byte[]?> Bodies(Game game)
        => PerRole.All.Where(role => role != game.World.Party.PlayerRole).ToDictionary(role => role, role => game.World.Party.Get(role)?.Appearance?.Customize);

    private static IEnumerable<IReadOnlyList<byte[]>> Parties()
        => Enumerable.Range(0, Deals).Select(seed => BotLooks.Deal(seed).Select(look => look ?? throw new AssertionException($"seed {seed} has no row for a body")).ToList());

    private static CharaMakeTypeRow Creator(byte[] look)
        => Enumerable.Range(0, 32).Select(row => Natives.Data.CharaMakeType((uint)row)!)
            .Single(row => (row.Race, row.Tribe, row.Sex) == (look[Race], look[Tribe], look[Sex]));

    private static IEnumerable<byte> Hairstyles(CharaMakeTypeRow creator)
        => creator.Menus.SingleOrDefault(menu => menu.Customize == Hairstyle) is { } menu
            ? menu.SubMenuParam.Take(menu.Count).Select(style => Natives.Data.CharaMakeFeature(style)!.Value)
            : [];

    // Zero for a part the race doesn't have.
    private static IEnumerable<byte> Listed(CharaMakeTypeRow creator, int part)
        => creator.Menus.SingleOrDefault(menu => menu.Customize == part) is { } menu ? menu.SubMenuGraphic.Take(menu.Count) : [0];
}
