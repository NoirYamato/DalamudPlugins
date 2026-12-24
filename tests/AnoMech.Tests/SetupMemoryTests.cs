using System.Reflection;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LimitCut;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

namespace AnoMech.Tests;

// The main window's setup across game restarts: the Role pick, the seat Rotate last gave, and per scenario its region, its
// strat by name and its settings, in a file of its own.
public class SetupMemoryTests
{
    private string path = "";

    [SetUp]
    public void PickAFile() => path = Path.Combine(Path.GetTempPath(), $"noirmech-setup-{Guid.NewGuid():N}.json");

    [TearDown]
    public void RemoveTheFile() => File.Delete(path);

    // A light party's Role pick and the eight-player one are kept apart; a file from before the first has it on Auto.
    [Test]
    public void ALightPartysRolePickIsKeptBesideTheEightPlayerOne()
    {
        var memory = new SetupMemory { Role = "M2" };
        Assert.That(memory.RememberLightRole("Healer"), Is.True);
        Assert.That(memory.RememberLightRole("Healer"), Is.False);
        memory.Save(path);

        var loaded = SetupMemory.Load(path);
        Assert.That((loaded.Role, loaded.LightRole), Is.EqualTo(("M2", "Healer")));

        File.WriteAllText(path, """{"Role":"M2"}""");
        Assert.That(SetupMemory.Load(path).LightRole, Is.EqualTo(SetupMemory.AutoRole));
    }

    // Start from, the limit break rows and a forced flare come back; the internal test pins don't.
    [Test]
    public void TheGauntletsSetupComesBackAfterARestart()
    {
        var scenario = new TopP6GauntletScenario();
        var overrides = (TopP6GauntletStateOverrides)scenario.SettingsOverrides;
        overrides.StartFrom = TopP6GauntletPart.CosmoMeteor;
        overrides.TankLimitBreaks = TopP6TankLimitBreaks.MagicNumber2;
        overrides.MeleeLimitBreaks = TopP6MeleeLimitBreaks.SecondAndTheEnrage;
        overrides.Flare.Mine = true;
        overrides.Parts = (TopP6GauntletPart.CosmoMeteor, TopP6GauntletPart.CosmoMeteor);
        overrides.PlayerPressesItsOwnLimitBreaks = true;
        var memory = new SetupMemory();
        memory.Remember("Rotate", scenario, scenario.AiStrats[0].Group, scenario.AiStrats[0].Name, checkSettings: true);
        memory.Save(path);

        var restarted = new TopP6GauntletScenario();
        var loaded = SetupMemory.Load(path);
        loaded.Find(restarted)!.RestoreSettings(restarted);

        var back = (TopP6GauntletStateOverrides)restarted.SettingsOverrides;
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Role, Is.EqualTo("Rotate"));
            Assert.That(loaded.Find(restarted)!.StratIndex(restarted, "EU"), Is.Zero);
            Assert.That(back.StartFrom, Is.EqualTo(TopP6GauntletPart.CosmoMeteor));
            Assert.That(back.TankLimitBreaks, Is.EqualTo(TopP6TankLimitBreaks.MagicNumber2));
            Assert.That(back.MeleeLimitBreaks, Is.EqualTo(TopP6MeleeLimitBreaks.SecondAndTheEnrage));
            Assert.That(back.Flare.Mine, Is.True);
            Assert.That(back.Parts, Is.Null);
            Assert.That(back.PlayerPressesItsOwnLimitBreaks, Is.False);
        });
    }

    // A setup kept under a menu entry's old name comes back under its new one: P6's entry was "P6 Gauntlet".
    [Test]
    public void ASetupKeptUnderAnEntrysOldNameComesBackUnderItsNewOne()
    {
        var memory = new SetupMemory();
        memory.Scenarios["The Omega Protocol — P6 Gauntlet"] = new ScenarioSetup
        {
            Region = "EU",
            Strat = "[LPDU] Light PF",
            Settings = ScenarioSettingsSync.Serialize(new TopP6GauntletStateOverrides { StartFrom = TopP6GauntletPart.CosmoMeteor }),
        };
        memory.Save(path);

        var restarted = new TopP6GauntletScenario();
        var loaded = SetupMemory.Load(path);
        loaded.Find(restarted)!.RestoreSettings(restarted);

        Assert.Multiple(() =>
        {
            Assert.That(restarted.FullName(), Is.EqualTo("The Omega Protocol — P6 Alpha Omega"));
            Assert.That(loaded.Scenarios.Keys, Is.EquivalentTo(new[] { restarted.FullName() }));
            Assert.That(((TopP6GauntletStateOverrides)restarted.SettingsOverrides).StartFrom, Is.EqualTo(TopP6GauntletPart.CosmoMeteor));
        });
    }

    // One kept under the new name already is the newer, and stays.
    [Test]
    public void ASetupKeptUnderTheNewNameWinsOverTheOldOne()
    {
        var memory = new SetupMemory();
        memory.Scenarios["The Omega Protocol — P6 Gauntlet"] = new ScenarioSetup { Region = "EU", Strat = "old" };
        memory.Scenarios["The Omega Protocol — P6 Alpha Omega"] = new ScenarioSetup { Region = "EU", Strat = "new" };
        memory.Save(path);

        var loaded = SetupMemory.Load(path);

        Assert.That(loaded.Scenarios.Keys, Is.EquivalentTo(new[] { "The Omega Protocol — P6 Alpha Omega" }));
        Assert.That(loaded.Scenarios["The Omega Protocol — P6 Alpha Omega"].Strat, Is.EqualTo("new"));
    }

    // An entry folded into a whole-phase one keeps its own setup, which is another scenario's: nothing is moved.
    [Test]
    public void AFoldedEntrysSetupIsNotMovedOntoTheWholePhase()
    {
        var memory = new SetupMemory();
        memory.Scenarios["The Omega Protocol — P5 Sigma"] = new ScenarioSetup { Region = "EU", Strat = "Standard" };
        memory.Save(path);

        var loaded = SetupMemory.Load(path);

        Assert.That(loaded.Scenarios.Keys, Is.EquivalentTo(new[] { "The Omega Protocol — P5 Sigma" }));
    }

    // DMU P4 took over the name of upstream's drill, whose Blizzard row held each of the five casts. A setup kept for the
    // drill gives the phase every other row they share.
    [Test]
    public void ASetupKeptWhileP4KefkaSaysWasADrillComesBackButForTheRowThatChanged()
    {
        var drill = new UmadP4KefkaSaysStateOverrides { ExdeathCast1Real = false, ExdeathCast2 = ExdeathCast2Mode.OppositeTo1, InfernoFirst = true };
        drill.BlizzardReal[0] = true;
        var restarted = new UmadP4KefkaSaysPhaseScenario();
        var memory = new SetupMemory();
        memory.Scenarios["Dancing Mad — P4 Kefka Says"] = new ScenarioSetup { Settings = ScenarioSettingsSync.Serialize(drill) };
        memory.Save(path);

        SetupMemory.Load(path).Find(restarted)!.RestoreSettings(restarted);

        var back = (UmadP4KefkaSaysPhaseStateOverrides)restarted.SettingsOverrides!;
        Assert.Multiple(() =>
        {
            Assert.That((back.ExdeathCast1Real, back.ExdeathCast2, back.InfernoFirst),
                Is.EqualTo(((bool?)false, ExdeathCast2Mode.OppositeTo1, (bool?)true)));
            Assert.That(back.BlizzardReal, Is.Null);
        });
    }

    // Every scenario's settings, each set away from its default, are the same after a save and a load.
    [Test]
    public void EveryScenariosSettingsComeBackAsTheyWere()
    {
        var before = ScenarioCatalog.Create().Scenarios;
        var after = ScenarioCatalog.Create().Scenarios;
        var memory = new SetupMemory();
        foreach (var scenario in before)
        {
            if (scenario.SettingsOverrides is { } overrides) MoveOffTheDefaults(overrides);
            memory.Remember(SetupMemory.AutoRole, scenario, null, null, checkSettings: true);
        }
        memory.Save(path);
        var loaded = SetupMemory.Load(path);

        Assert.Multiple(() =>
        {
            foreach (var (saved, restarted) in before.Zip(after))
            {
                loaded.Find(restarted)!.RestoreSettings(restarted);
                var kept = ScenarioSettingsSync.Serialize(saved.SettingsOverrides);
                if (saved.SettingsOverrides != null) Assert.That(kept, Is.Not.Null, $"{saved.FullName()}: its settings can't be written");
                Assert.That(ScenarioSettingsSync.Serialize(restarted.SettingsOverrides), Is.EqualTo(kept), saved.FullName());
            }
        });
    }

    // Region buttons pick among the strats, and the name picks inside the region: P5 Delta's EU strat is first, NA's
    // "Standard" second.
    [TestCase("EU", "[LPDU] Light PF", 0)]
    [TestCase("NA", "Standard", 1)]
    [TestCase("EU", "Standard", null)]
    [TestCase("NA", "A strat a later build dropped", null)]
    public void AStratComesBackByNameInItsRegion(string region, string strat, int? index)
        => Assert.That(new ScenarioSetup { Region = region, Strat = strat }.StratIndex(new TopP5DeltaScenario(), region), Is.EqualTo(index));

    [TestCase(null)]
    [TestCase("{ this is not json")]
    [TestCase("{\"Role\":null,\"Scenarios\":null}")]
    [TestCase("{\"RotateSeat\":\"Rotate\"}")]
    public void AMissingOrUnreadableFileGivesTheDefaults(string? text)
    {
        if (text is not null) File.WriteAllText(path, text);
        var rotation = new SeatRotation();

        var loaded = SetupMemory.Load(path);
        loaded.RestoreRotation(rotation);

        Assert.That(loaded.Role, Is.EqualTo(SetupMemory.AutoRole));
        Assert.That(loaded.Scenarios, Is.Empty);
        Assert.That(rotation.Last, Is.Null);
    }

    // After a restart the role of the seat Rotate last gave goes on alternating from it, on any job of the role: a WAR played
    // MT, so a WAR or a DRK gets OT, where Auto would give MT. The other role starts from the seat Auto gives, though it had
    // a turn before: a DRG played M2 gets M2.
    [Test]
    public void RotateGoesOnFromTheSeatItLastGave()
    {
        var rotation = new SeatRotation();
        rotation.Played(rotation.Next((uint)JobId.Dragoon));
        rotation.Played(rotation.Next((uint)JobId.Warrior));
        var memory = new SetupMemory();
        memory.RememberRotation(rotation);
        memory.Save(path);

        var restarted = new SeatRotation();
        SetupMemory.Load(path).RestoreRotation(restarted);

        Assert.Multiple(() =>
        {
            Assert.That(rotation.Next((uint)JobId.Dragoon), Is.EqualTo(PartyRole.MeleeDpsA), "without the restart");
            Assert.That(restarted.Next((uint)JobId.Warrior), Is.EqualTo(PartyRole.OffTank));
            Assert.That(restarted.Next((uint)JobId.DarkKnight), Is.EqualTo(PartyRole.OffTank));
            Assert.That(restarted.Next((uint)JobId.Dragoon), Is.EqualTo(PartyRole.MeleeDpsB));
            Assert.That(restarted.Next((uint)JobId.WhiteMage), Is.EqualTo(PartyRole.RegenHealer));
        });
    }

    [Test]
    public void OnlyANewSeatOfTheRotationIsSaved()
    {
        var rotation = new SeatRotation();
        var memory = new SetupMemory();

        Assert.Multiple(() =>
        {
            Assert.That(memory.RememberRotation(rotation), Is.False, "no seat given yet");
            rotation.Played(PartyRole.OffTank);
            Assert.That(memory.RememberRotation(rotation), Is.True, "a seat given");
            Assert.That(memory.RememberRotation(rotation), Is.False, "nothing changed");
            rotation.Played(PartyRole.RegenHealer);
            Assert.That(memory.RememberRotation(rotation), Is.False, "a healer's seat");
            Assert.That(memory.RotateSeat, Is.EqualTo("OT"));
        });
    }

    [Test]
    public void OnlyAChangeIsSaved()
    {
        var scenario = new TopP6GauntletScenario();
        var overrides = (TopP6GauntletStateOverrides)scenario.SettingsOverrides;
        var memory = new SetupMemory();

        Assert.Multiple(() =>
        {
            Assert.That(memory.Remember("Auto", scenario, null, "x", checkSettings: true), Is.True, "a scenario first seen");
            Assert.That(memory.Remember("Auto", scenario, null, "x", checkSettings: true), Is.False, "nothing changed");
            Assert.That(memory.Remember("MT", null, null, null, checkSettings: true), Is.True, "the Role pick");
            Assert.That(memory.Remember("MT", scenario, null, "y", checkSettings: false), Is.True, "the strat");
            overrides.StartFrom = TopP6GauntletPart.MagicNumber;
            Assert.That(memory.Remember("MT", scenario, null, "y", checkSettings: false), Is.False, "settings left unread");
            Assert.That(memory.Remember("MT", scenario, null, "y", checkSettings: true), Is.True, "the settings");
        });
    }

    // A session seats everyone itself: the Role pick it forces isn't kept, and the window hears once that it ended, to put
    // the kept one back.
    [TestCase(SessionMode.Host)]
    [TestCase(SessionMode.Peer)]
    public void ASessionsRolePickIsNotKept(SessionMode session)
    {
        var memory = new SetupMemory();
        memory.Remember("Rotate", null, null, null, checkSettings: true);

        Assert.Multiple(() =>
        {
            Assert.That(memory.Track(session), Is.Null, "a session begins");
            Assert.That(memory.Remember(SetupMemory.AutoRole, null, null, null, checkSettings: true), Is.False, "the session's pick");
            Assert.That(memory.Role, Is.EqualTo("Rotate"));
            Assert.That(memory.Track(session), Is.Null, "the session goes on");
            Assert.That(memory.Track(SessionMode.Local), Is.EqualTo(session), "the session ends");
            Assert.That(memory.Track(SessionMode.Local), Is.Null, "said once");
            Assert.That(memory.Remember("Rotate", null, null, null, checkSettings: true), Is.False, "the kept pick back");
        });
    }

    // A host picks its own strat and settings in a session, and keeps them.
    [Test]
    public void AHostsPicksInASessionAreKept()
    {
        var scenario = new TopP5DeltaScenario();
        var memory = new SetupMemory();
        memory.Remember("MT", scenario, "EU", "[LPDU] Light PF", checkSettings: true);
        memory.Track(SessionMode.Host);

        ((TopP5DeltaStateOverrides)scenario.SettingsOverrides).Automarkers = Automarkers.Off;

        Assert.That(memory.Remember(SetupMemory.AutoRole, scenario, "NA", "Standard", checkSettings: true), Is.True);
        Assert.That(memory.Find(scenario)!.Strat, Is.EqualTo("Standard"));
        Assert.That(memory.Find(scenario)!.Settings, Is.EqualTo(ScenarioSettingsSync.Serialize(scenario.SettingsOverrides)));
        Assert.That(memory.Role, Is.EqualTo("MT"));
    }

    // A guest plays the host's scenario, strat and settings, none of them its own.
    [Test]
    public void AGuestsSessionLeavesItsScenarioAsKept()
    {
        var scenario = new TopP5DeltaScenario();
        var memory = new SetupMemory();
        memory.Remember("MT", scenario, "EU", "[LPDU] Light PF", checkSettings: true);
        var kept = memory.Find(scenario)!.Settings;
        memory.Track(SessionMode.Peer);

        ((TopP5DeltaStateOverrides)scenario.SettingsOverrides).Automarkers = Automarkers.Off;

        Assert.Multiple(() =>
        {
            Assert.That(memory.Remember(SetupMemory.AutoRole, scenario, "EU", "[LPDU] Light PF", checkSettings: true), Is.False);
            Assert.That(memory.RememberSettings([scenario]), Is.False);
            Assert.That(memory.Find(scenario)!.Settings, Is.EqualTo(kept));
            Assert.That(memory.Track(SessionMode.Local), Is.EqualTo(SessionMode.Peer));
        });
    }

    // Read on unload and after a session: the settings of every scenario kept, which a switch or a session may have left
    // unread, and nothing of a scenario never shown.
    [Test]
    public void EverySettingKeptIsReadAgain()
    {
        var shown = new TopP5DeltaScenario();
        var neverShown = new TopP6GauntletScenario();
        var memory = new SetupMemory();
        memory.Remember(SetupMemory.AutoRole, shown, "EU", "[LPDU] Light PF", checkSettings: false);

        ((TopP5DeltaStateOverrides)shown.SettingsOverrides).Automarkers = Automarkers.Off;
        ((TopP6GauntletStateOverrides)neverShown.SettingsOverrides).StartFrom = TopP6GauntletPart.MagicNumber;

        Assert.Multiple(() =>
        {
            Assert.That(memory.RememberSettings([shown, neverShown]), Is.True);
            Assert.That(memory.RememberSettings([shown, neverShown]), Is.False, "nothing changed since");
            Assert.That(memory.Find(shown)!.Settings, Is.EqualTo(ScenarioSettingsSync.Serialize(shown.SettingsOverrides)));
            Assert.That(memory.Find(shown)!.Strat, Is.EqualTo("[LPDU] Light PF"));
            Assert.That(memory.Find(shown)!.Region, Is.EqualTo("EU"));
            Assert.That(memory.Find(neverShown), Is.Null);
        });
    }

    // TEA Limit Cut's settings as a build that offered Automarkers kept them, On among them: TEA has none now, and the
    // rest of the setup comes back.
    [Test]
    public void ALimitCutSetupKeptWithItsAutomarkersComesBackWithoutThem()
    {
        var kept = new TeaP1LimitCutScenario();
        var memory = new SetupMemory();
        memory.Scenarios[kept.FullName()] = new ScenarioSetup
        {
            Region = "EU",
            Strat = "[LPDU] Light PF",
            Settings = "{\"FirstBlasters\":2,\"Automarkers\":0,\"Number\":{\"Mine\":3,\"Seats\":[null,null,null,null,null,null,5,null],\"AnySet\":true}}",
        };
        memory.Save(path);

        var restarted = new TeaP1LimitCutScenario();
        var loaded = SetupMemory.Load(path).Find(restarted)!;
        loaded.RestoreSettings(restarted);

        var back = (TeaP1LimitCutStateOverrides)restarted.SettingsOverrides;
        Assert.Multiple(() =>
        {
            Assert.That(loaded.StratIndex(restarted, "EU"), Is.Zero);
            Assert.That(back.FirstBlasters, Is.EqualTo(TeaP1FirstBlasters.NorthSouth));
            Assert.That(back.Number.Mine, Is.EqualTo(3));
            Assert.That(back.Number[PartyRole.PhysRangedDps], Is.EqualTo(5));
            Assert.That(ScenarioSettingsSync.Serialize(back), Does.Not.Contain("Automarkers"));
        });
    }

    // TEA P1 Living Liquid's and P2 BJCC's settings kept with a later part picked in Start from: the run starts there, its
    // track from where the fight's clock stands, and the rest of the setup comes back.
    [Test]
    public void ALivingLiquidOrBjccSetupKeptWithItsStartFromComesBackWithIt()
    {
        var memory = new SetupMemory();
        memory.Scenarios[new TeaP1LivingLiquidScenario().FullName()] = new ScenarioSetup
        {
            Region = "EU", Strat = "[LPDU] Light PF", Settings = "{\"StartFrom\":2,\"Tornadoes1\":2,\"DrainageStartsOn\":1}",
        };
        memory.Scenarios[new TeaP2BjccScenario().FullName()] = new ScenarioSetup
        {
            Region = "EU", Strat = "[LPDU] Light PF", Settings = "{\"StartFrom\":40,\"Chakrams\":2,\"IceOn\":1}",
        };
        memory.Save(path);

        var liquid = new TeaP1LivingLiquidScenario();
        var bjcc = new TeaP2BjccScenario();
        var loaded = SetupMemory.Load(path);
        loaded.Find(liquid)!.RestoreSettings(liquid);
        loaded.Find(bjcc)!.RestoreSettings(bjcc);

        var liquids = (TeaP1LivingLiquidStateOverrides)liquid.SettingsOverrides;
        var bjccs = (TeaP2BjccStateOverrides)bjcc.SettingsOverrides;
        Assert.Multiple(() =>
        {
            Assert.That((liquids.Tornadoes1, liquids.DrainageStartsOn),
                Is.EqualTo(((TeaP1OpenQuarter?)TeaP1OpenQuarter.East, (TeaP1DrainageStartsOn?)TeaP1DrainageStartsOn.Others)));
            Assert.That((bjccs.Chakrams, bjccs.IceOn), Is.EqualTo(((TeaP2ChakramAxis?)TeaP2ChakramAxis.EastWest, (TeaP2BjccIceOn?)TeaP2BjccIceOn.OffTank)));
            Assert.That(TeaP1LivingLiquidParts.From(liquids), Is.EqualTo(new TeaP1LivingLiquidParts(TeaP1LivingLiquidPart.Cascade2, TeaP1LivingLiquidPart.LimitCut)));
            Assert.That(TeaP2BjccParts.From(bjccs), Is.EqualTo(new TeaP2BjccParts(TeaP2BjccPart.SuperJump, TeaP2BjccPart.SuperJump)));
            Assert.That(((IScenario)liquid).BgmSecondsAtStart, Is.EqualTo(TeaP1LivingLiquidParts.FightClock(TeaP1LivingLiquidPart.Cascade2)));
            Assert.That(((IScenario)bjcc).BgmSecondsAtStart, Is.EqualTo(TeaP2BjccParts.FightClock(TeaP2BjccPart.SuperJump)));
        });
    }

    // TEA P4's alpha rows come back; the internal test pins, alpha's dealing and its crosses drawn ahead among them, don't.
    [Test]
    public void APerfectAlexanderSetupComesBackWithItsAlphaRowsAndWithoutItsPins()
    {
        var scenario = new TeaP4PerfectAlexanderScenario();
        var overrides = (TeaP4PerfectAlexanderStateOverrides)scenario.SettingsOverrides;
        overrides.AlphaRole.Mine = TeaP4AlphaRole.SharedSentence;
        overrides.AlphaFirst = TeaP4Order.Stillness;
        overrides.AlphaSecond = TeaP4Order.Stillness;
        overrides.AlphaSafeClone = TeaP4SafeClone.NorthNorthEast;
        overrides.Parts = (TeaP4PerfectAlexanderPart.Alpha, TeaP4PerfectAlexanderPart.Alpha);
        overrides.AlphaOrderPin = PerRole.All;
        overrides.CrossOmens = true;
        var memory = new SetupMemory();
        memory.Remember(SetupMemory.AutoRole, scenario, scenario.AiStrats[0].Group, scenario.AiStrats[0].Name, checkSettings: true);
        memory.Save(path);

        var restarted = new TeaP4PerfectAlexanderScenario();
        SetupMemory.Load(path).Find(restarted)!.RestoreSettings(restarted);

        var back = (TeaP4PerfectAlexanderStateOverrides)restarted.SettingsOverrides;
        Assert.Multiple(() =>
        {
            Assert.That((back.AlphaRole.Mine, back.AlphaFirst, back.AlphaSecond, back.AlphaSafeClone),
                Is.EqualTo(((TeaP4AlphaRole?)TeaP4AlphaRole.SharedSentence, (TeaP4Order?)TeaP4Order.Stillness, (TeaP4Order?)TeaP4Order.Stillness,
                    (TeaP4SafeClone?)TeaP4SafeClone.NorthNorthEast)));
            Assert.That((back.Parts, back.AlphaOrderPin, back.CrossOmens),
                Is.EqualTo(((ValueTuple<TeaP4PerfectAlexanderPart, TeaP4PerfectAlexanderPart>?)null, (IReadOnlyList<PartyRole>?)null, false)));
        });
    }

    // TEA P4's beta rows come back; the internal test pins, beta's dealing, its north clone and its Radiant jumper, don't.
    [Test]
    public void APerfectAlexanderSetupComesBackWithItsBetaRowsAndWithoutItsPins()
    {
        var scenario = new TeaP4PerfectAlexanderScenario();
        var overrides = (TeaP4PerfectAlexanderStateOverrides)scenario.SettingsOverrides;
        overrides.BetaRole.Mine = TeaP4BetaRole.DarkNothing;
        overrides.BetaOpticalSight = TeaP4OpticalSightKind.Stack;
        overrides.BetaRadiantSacrament = TeaP4RadiantSide.South;
        overrides.BetaOrderPin = PerRole.All;
        overrides.BetaNorthClone = 22.5f;
        overrides.BetaRadiantJumper = 67.5f;
        var memory = new SetupMemory();
        memory.Remember(SetupMemory.AutoRole, scenario, scenario.AiStrats[0].Group, scenario.AiStrats[0].Name, checkSettings: true);
        memory.Save(path);

        var restarted = new TeaP4PerfectAlexanderScenario();
        SetupMemory.Load(path).Find(restarted)!.RestoreSettings(restarted);

        var back = (TeaP4PerfectAlexanderStateOverrides)restarted.SettingsOverrides;
        Assert.Multiple(() =>
        {
            Assert.That((back.BetaRole.Mine, back.BetaOpticalSight, back.BetaRadiantSacrament),
                Is.EqualTo(((TeaP4BetaRole?)TeaP4BetaRole.DarkNothing, (TeaP4OpticalSightKind?)TeaP4OpticalSightKind.Stack,
                    (TeaP4RadiantSide?)TeaP4RadiantSide.South)));
            Assert.That((back.BetaOrderPin, back.BetaNorthClone, back.BetaRadiantJumper),
                Is.EqualTo(((IReadOnlyList<PartyRole>?)null, (float?)null, (float?)null)));
        });
    }

    // Each public setting a peer would be sent, on a value other than the fresh one it has: bools flipped, enums on
    // their last member, or their first where the last is the default, numbers on 1, or 2 from 1, and a per-player
    // setting's own value the same way.
    private static void MoveOffTheDefaults(object overrides)
    {
        foreach (var property in overrides.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || !property.CanWrite) continue;
            if (OffDefault(property.PropertyType, property.GetValue(overrides)) is { } value) property.SetValue(overrides, value);
            else if (property.GetValue(overrides) is IPerRoleSetting perRole
                     && perRole.GetType().GetProperty(nameof(PerRoleSetting<bool>.Mine)) is { } mine
                     && OffDefault(mine.PropertyType, mine.GetValue(perRole)) is { } own)
                mine.SetValue(perRole, own);
        }
    }

    private static object? OffDefault(Type type, object? fresh)
    {
        var plain = Nullable.GetUnderlyingType(type) ?? type;
        if (plain == typeof(bool)) return fresh is not true;
        if (plain == typeof(int)) return fresh is 1 ? 2 : 1;
        if (plain == typeof(float)) return fresh is 1f ? 2f : 1f;
        if (!plain.IsEnum) return OneOfItsOwn(plain, fresh);
        var members = Enum.GetValues(plain);
        var last = members.GetValue(members.Length - 1);
        return Equals(last, fresh) ? members.GetValue(0) : last;
    }

    // A row of a type that names its own values (Direction.N, GlitchType.Far): the settings window picks one of them.
    private static object? OneOfItsOwn(Type type, object? fresh)
    {
        var values = type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == type)
            .Select(field => field.GetValue(null))
            .ToList();
        if (values.Count == 0) return null;
        return Equals(values[^1], fresh) ? values[0] : values[^1];
    }
}
