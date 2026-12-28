using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Tfv;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P3Titan;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Tests;

// Whom the bots' rotations hit in the fights where a player has to leave an enemy alone or kill one first.
public class BotAttacksInFightsTests
{
    private sealed record Hit(float Time, SimPartyNpc Bot, SimEnemy Enemy, ScenarioProbe Probe)
    {
        public uint On => Enemy.SpawnConfig.BNpcBaseId;
    }

    // What `look` makes of every hit of a bot's on an enemy, the moment it lands.
    private static List<T> Hits<T>(Type scenario, int seed, float stopAt, Func<Hit, T> look, Action<object>? overrides = null)
    {
        var seen = 0;
        var hits = new List<T>();
        ScenarioRun.Execute(scenario, 0, seed, new ScenarioRunOptions
        {
            StopAt = stopAt, Configure = config => config.BotRotations = true, Overrides = overrides,
            Probe = probe =>
            {
                var rows = probe.Fake.Timeline.Rows;
                for (; seen < rows.Count; seen++)
                {
                    var row = rows[seen];
                    if (row["kind"] != "ability") continue;
                    if (probe.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.EntityId.ToString("X8") == row["target"]) is not { } enemy) continue;
                    if (probe.World.Party.AllMembers().OfType<SimPartyNpc>().FirstOrDefault(bot => bot.EntityId.ToString("X8") == row["actor"]) is not { } bot) continue;
                    hits.Add(look(new Hit(float.Parse(row["t"], CultureInfo.InvariantCulture), bot, enemy, probe)));
                }
            },
        });
        return hits;
    }

    // ── Left alone ──────────────────────────────────────────────────────

    // A Packet Filter shields whichever Omega is in its form, and the two trade forms in Party Synergy.
    [Test]
    public void NobodyHitsTheOmegaTheirPacketFilterShields([Values] bool tradedAlready)
    {
        var hits = Hits(typeof(TopP2OmegaMFScenario), 3, tradedAlready ? 20f : 83.5f, hit =>
        {
            var m = hit.Enemy.HasStatus(TopConstants.StatusId.OmegaM_D7E);
            return (m, hit.Bot.HasStatus(TopP2Constants.P2StatusId.PacketFilterM), hit.Bot.HasStatus(TopP2Constants.P2StatusId.PacketFilterF),
                hit.On == TopConstants.BNpcBaseId.OmegaM);
        }, overrides => { if (tradedAlready) ((TopP2OmegaMFStateOverrides)overrides).StartFrom = TopP2OmegaMFPart.LimitlessSynergy; });

        var filtered = hits.Where(hit => hit.Item2 || hit.Item3).ToList();
        Assert.That(filtered.Where(hit => hit.m ? hit.Item2 : hit.Item3), Is.Empty);
        // Omega-M's base is hit in his own form and, once they have traded, in hers.
        Assert.That(filtered.Select(hit => (hit.m, hit.Item4)).Distinct(),
            Is.EquivalentTo(tradedAlready ? new[] { (true, false), (false, true) } : new[] { (true, true), (false, false), (true, false), (false, true) }));
    }

    [Test]
    public void InADecisiveBattleEveryoneHitsTheirOwnBoss()
    {
        var hits = Hits(typeof(UmadP3ExdeathChaosScenario), 3, 34f, hit =>
            (Chaos: hit.On == UmadConstants.BNpcBaseId.ChaosP3, Walled: hit.Enemy.HasStatus(UmadConstants.StatusId.EpicVillain) || hit.Enemy.HasStatus(UmadConstants.StatusId.FatedVillain),
                Epic: hit.Bot.HasStatus(UmadConstants.StatusId.EpicHero)));

        Assert.That(hits.Where(hit => hit.Walled).Distinct().Select(hit => (hit.Chaos, hit.Epic)), Is.EquivalentTo(new[] { (true, true), (false, false) }));
    }

    [Test]
    public void EachVengeanceHitsTheBossItHurtsAndNobodyTheFlameborn()
    {
        var hits = Hits(typeof(TfvScenario), 3, 80f, hit => (hit.On, TfvVengeance.ColourOf(hit.Bot)))
            .Concat(Hits(typeof(TfvScenario), 3, 60f, hit => (hit.On, TfvVengeance.ColourOf(hit.Bot)),
                overrides => ((TfvStateOverrides)overrides).StartFrom = TfvPart.FeveredFlame));

        Assert.That(hits.Where(hit => hit.Item2 is not null).Distinct(), Is.EquivalentTo(new (uint, TfvColour?)[]
            { (TfvConstants.BNpcBaseId.EminentGrief, TfvColour.Light), (TfvConstants.BNpcBaseId.DevouredEater, TfvColour.Dark) }));
    }

    [Test]
    public void NobodyHitsAnEnemyThatIsInvincible()
    {
        var hits = Hits(typeof(TopP2OmegaMFScenario), 3, 50f, hit => (hit.Time, hit.On, Invincible: hit.Enemy.HasStatus(TopP2Constants.P2StatusId.Invincibility)),
            overrides => ((TopP2OmegaMFStateOverrides)overrides).StartFrom = TopP2OmegaMFPart.LimitlessSynergy);

        Assert.That(hits, Is.Not.Empty);
        Assert.That(hits.Where(hit => hit.Invincible), Is.Empty);
    }

    // A doll goes after whoever hits it first, and one that dies can't be fed.
    [Test]
    public void AJagdDollIsHitByItsHolderAloneAndUntilItIsReadyToBeFed()
    {
        var hits = Hits(typeof(TeaP1LivingLiquidScenario), 3, 50f, hit =>
        {
            var doll = ((TeaP1LivingLiquidScenario)hit.Probe.Game.ActiveScenario!).Fight!.Dolls.All.FirstOrDefault(doll => doll.Enemy == hit.Enemy);
            return (Doll: doll, Own: ReferenceEquals(doll?.Holder, hit.Bot), Health: doll?.Health(hit.Time) ?? 1f);
        });

        var onDolls = hits.Where(hit => hit.Doll is not null).ToList();
        Assert.That(onDolls, Is.Not.Empty);
        Assert.That(onDolls.Select(hit => hit.Own), Has.All.True);
        Assert.That(onDolls.Select(hit => hit.Health), Has.All.AtLeast(TeaP1Constants.P1Rules.DollIsReadyUnder - 0.01f));
        Assert.That(hits.Any(hit => hit.Doll is null), Is.True);
    }

    // ── Killed first ────────────────────────────────────────────────────

    [Test]
    public void TheCrystalsOfLightAreKilledAndThoseOfDarknessLeftAlone()
    {
        var hits = Hits(typeof(FruP2UsurperScenario), 3, 75f, hit => hit.On, overrides => ((FruP2UsurperStateOverrides)overrides).StartFrom = FruP2UsurperPart.Intermission);

        Assert.That(hits, Has.Member(FruP2Constants.P2BNpcBaseId.CrystalOfLight));
        Assert.That(hits, Has.Member(FruP2Constants.P2BNpcBaseId.IceVeil));
        Assert.That(hits, Has.No.Member(FruP2Constants.P2BNpcBaseId.CrystalOfDarkness));
    }

    [Test]
    public void TheNailsAreHitOneAfterTheOther()
    {
        var hits = Hits(typeof(UwuP2IfritScenario), 3, 36f, hit => (hit.Time, hit.Enemy, hit.On, hit.Bot.Role),
            overrides => ((UwuP2IfritStateOverrides)overrides).StartFrom = UwuP2IfritPart.InfernalNails);

        var nails = hits.Where(hit => hit.On == UwuConstants.BNpcBaseId.InfernalNail).ToList();
        Assert.That(nails.Select(hit => hit.Enemy).Distinct().Count(), Is.EqualTo(4));
        Assert.That(nails.Zip(nails.Skip(1)).Count(pair => pair.First.Enemy != pair.Second.Enemy), Is.EqualTo(3));
    }

    [Test]
    public void TheHealersGaolIsBrokenByTheParty()
    {
        var hits = Hits(typeof(UwuP3TitanScenario), 3, 32f, hit => (hit.On, hit.Bot.Role),
            overrides => ((UwuP3TitanStateOverrides)overrides).StartFrom = UwuP3TitanPart.SecondJump);

        Assert.That(hits.Where(hit => hit.On == UwuConstants.BNpcBaseId.GraniteGaol).Select(hit => hit.Role).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
    }

    [Test]
    public void SuppressionsGaolIsBrokenByTheParty()
    {
        var hits = Hits(typeof(UwuP4UltimaScenario), 3, 45f, hit => (hit.On, hit.Bot.Role),
            overrides => ((UwuP4UltimaStateOverrides)overrides).StartFrom = UwuP4Part.Suppression);

        Assert.That(hits.Where(hit => hit.On == UwuConstants.BNpcBaseId.GraniteGaol).Select(hit => hit.Role).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
    }

    // ── Still ───────────────────────────────────────────────────────────

    // Only the player is judged, but a bot casting through Ordained Stillness would teach the wrong thing.
    [Test]
    public void EveryoneIsStillAsOrdainedStillnessResolves()
    {
        var names = PartyPresets.Standard.Select(preset => preset.Name).ToHashSet();
        var used = new List<float>();
        var resolved = new List<float>();
        ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), 0, 4, new ScenarioRunOptions
        {
            StopAt = 60f, Configure = config => config.BotRotations = true, Overrides = overrides => ((TeaP4PerfectAlexanderStateOverrides)overrides).FirstOrder = TeaP4Order.Stillness,
            Probe = probe =>
            {
                var rows = probe.Fake.Timeline.Rows;
                used = rows.Where(row => names.Contains(row["actor_name"]) && row["kind"] is "cast" or "ability" && names.Contains(row["actor_name"]))
                    .Select(row => float.Parse(row["t"], CultureInfo.InvariantCulture)).ToList();
                resolved = rows.Where(row => row["kind"] == "ability" && row["id"] is "18558" or "18559" or "18560" or "18561")
                    .Select(row => float.Parse(row["t"], CultureInfo.InvariantCulture)).ToList();
            },
        });
        Assert.That(resolved, Is.Not.Empty);
        Assert.That(used.Where(at => at > resolved[0] - 1.4f && at < resolved[0] + 0.2f), Is.Empty);
        Assert.That(used.Any(at => at < resolved[0] - 2f), Is.True);
    }
}
