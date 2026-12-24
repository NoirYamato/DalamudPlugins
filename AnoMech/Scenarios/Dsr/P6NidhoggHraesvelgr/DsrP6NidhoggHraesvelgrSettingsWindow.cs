using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P6WrothFlames;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

public sealed class DsrP6NidhoggHraesvelgrSettingsWindow
{
    private static readonly string[] PartLabels =
        ["Wyrmsbreath 1", "Akh Afah and Hallowed Wings", "Wroth Flames", "Akh Afah 2", "Wyrmsbreath 2"];
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public DsrP6NidhoggHraesvelgrStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Wyrmsbreath 1 plays the whole phase, from the dragons' arrival to both falling. A later start has both in place at "
        + "the health the fight has them at, and Mortal Vow and Mortal Atonement on whoever would carry them by then.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrP6NidhoggHraesvelgrParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (!SettingsGrid.Begin("##dsrp6dragons")) return;
        Overrides.StartFrom = StartFromSetting.Row("##dsrp6start", Overrides.StartFrom, DsrP6NidhoggHraesvelgrParts.All, PartLabels, StartFromTip);

        SettingsGrid.Section("Wyrmsbreath 1");
        Overrides.FirstGlow = Glow("1", Overrides.FirstGlow);
        if (solo) Tether("1", Overrides.FirstTether);

        SettingsGrid.Section("Mortal Vow and Akh Afah 1");
        Overrides.FirstMortalVow = SettingsGrid.Seat("First Mortal Vow:", "##dsrp6vow", Overrides.FirstMortalVow, Dps,
            "The DPS it lands on. LPDU passes it on to a tank, the other tank, M1 (M2 if M1 had it) and the caster.");
        Overrides.FirstNidhoggStack = Stack("1", Overrides.FirstNidhoggStack);
        Overrides.FirstHealthLead = HealthLead("1", Overrides.FirstHealthLead);

        SettingsGrid.Section("Hallowed Wings 1");
        Overrides.FirstWing = Wing("1", Overrides.FirstWing);
        Overrides.FirstPlumes = Plumes("1", Overrides.FirstPlumes);
        Overrides.NidhoggDives = Choice("Nidhogg dives:", "##dsrp6dive1", Overrides.NidhoggDives, ["West", "East"], "The half his Cauterize takes.");
        Overrides.NidhoggDivesFrom = Choice("Nidhogg from:", "##dsrp6from1", Overrides.NidhoggDivesFrom, ["North", "South"]);

        SettingsGrid.Section("Wroth Flames");
        if (solo) Flame();
        Overrides.SecondWave = SettingsGrid.Directions("Second orbs:", "##dsrp6orbs", Overrides.SecondWave, Direction.Intercardinal,
            "The corner the second wave comes in; the third comes in the opposite one.");
        Overrides.HraesvelgrDives = Choice("Hraesvelgr dives:", "##dsrp6lane", Overrides.HraesvelgrDives, ["West", "Centre", "East"],
            "The party starts Akh Morn against the west wall, or the east one when he dives down the west.");
        Overrides.HraesvelgrDivesFrom = Choice("Hraesvelgr from:", "##dsrp6from2", Overrides.HraesvelgrDivesFrom, ["North", "South"]);
        Overrides.FirstBand = Choice("Nidhogg:", "##dsrp6band1", Overrides.FirstBand, ["Hot Tail", "Hot Wing"]);

        SettingsGrid.Section("Akh Afah 2");
        Overrides.SecondNidhoggStack = Stack("2", Overrides.SecondNidhoggStack);
        Overrides.SecondHealthLead = HealthLead("2", Overrides.SecondHealthLead);

        SettingsGrid.Section("Hallowed Wings 2");
        Overrides.SecondWing = Wing("2", Overrides.SecondWing);
        Overrides.SecondPlumes = Plumes("2", Overrides.SecondPlumes);
        Overrides.SecondBand = Choice("Nidhogg:", "##dsrp6band2", Overrides.SecondBand, ["Hot Tail", "Hot Wing"]);

        SettingsGrid.Section("Wyrmsbreath 2");
        Overrides.SecondGlow = Glow("2", Overrides.SecondGlow);
        if (solo) Tether("2", Overrides.SecondTether);
        Overrides.NidhoggDivesLast = Choice("Nidhogg dives last:", "##dsrp6last", Overrides.NidhoggDivesLast, ["West", "East"],
            "The half his last Cauterize takes; Hraesvelgr takes the other. Freezing goes under Nidhogg, Boiling under Hraesvelgr.");
        SettingsGrid.End();
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.FirstTether.Clear();
            Overrides.SecondTether.Clear();
            Overrides.Flame.Clear();
        }
        if (SettingsGrid.Begin("##dsrp6dragonsplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp6seat", editingSeat);
            SettingsGrid.Section("Wyrmsbreath 1");
            Tether("1", Overrides.FirstTether);
            SettingsGrid.Section("Wroth Flames");
            Flame();
            SettingsGrid.Section("Wyrmsbreath 2");
            Tether("2", Overrides.SecondTether);
            SettingsGrid.ForcedRecapRow("First tethers set:", Overrides.FirstTether);
            SettingsGrid.ForcedRecapRow("Flames set:", Overrides.Flame);
            SettingsGrid.ForcedRecapRow("Second tethers set:", Overrides.SecondTether);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.FirstGlow = Overrides.SecondGlow = null;
        Overrides.FirstMortalVow = Overrides.FirstNidhoggStack = Overrides.SecondNidhoggStack = null;
        Overrides.FirstHealthLead = Overrides.SecondHealthLead = null;
        Overrides.FirstWing = Overrides.SecondWing = null;
        Overrides.FirstPlumes = Overrides.SecondPlumes = null;
        Overrides.NidhoggDives = Overrides.NidhoggDivesLast = null;
        Overrides.NidhoggDivesFrom = Overrides.HraesvelgrDivesFrom = null;
        Overrides.SecondWave = null;
        Overrides.HraesvelgrDives = null;
        Overrides.FirstBand = Overrides.SecondBand = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.FirstTether.Mine = null;
        Overrides.SecondTether.Mine = null;
        Overrides.Flame.Mine = null;
    }

    private static DsrP6Glow? Glow(string turn, DsrP6Glow? current)
        => Choice("Mouths glowing:", $"##dsrp6glow{turn}", current, ["Both", "Nidhogg's", "Hraesvelgr's"],
            "Both: the tanks share an orb from each. One: that dragon breathes straight ahead and the other's tank takes a blast away from everyone.");

    private void Tether(string turn, PerRoleSetting<DsrP6Breath> setting)
        => DsrSettings.NeverOnATank("tether:", setting, editingSeat,
            () => SettingsGrid.PlayerRadios("tether:", $"##dsrp6tether{turn}", setting, editingSeat, Enum.GetValues<DsrP6Breath>(), ["Fire", "Ice"],
                "Fire from Nidhogg, ice from Hraesvelgr."));

    private void Flame()
        => SettingsGrid.PlayerRadios("flames:", "##dsrp6flame", Overrides.Flame, editingSeat, Enum.GetValues<WrothFlame>(), ["Spreading", "Entangled", "None"]);

    private static PartyRole? Stack(string turn, PartyRole? current)
        => SettingsGrid.Seat("Nidhogg's stack:", $"##dsrp6stack{turn}", current, Healers, "The healer Nidhogg's Akh Afah goes to; Hraesvelgr's goes to the other.");

    private static DsrP6HealthLead? HealthLead(string turn, DsrP6HealthLead? current)
        => Choice("Health tether:", $"##dsrp6lead{turn}", current, ["None", "Hit Nidhogg", "Hit Hraesvelgr"],
            "The tether between the dragons during Akh Afah: dark says Nidhogg has too much health, light Hraesvelgr. It shows and never fails a run.");

    private static DsrP6Half? Wing(string turn, DsrP6Half? current)
        => Choice("Half struck:", $"##dsrp6wing{turn}", current, ["North", "South"], "His right wing strikes the north half, his left the south.");

    private static DsrP6Plumes? Plumes(string turn, DsrP6Plumes? current)
        => Choice("Plumes:", $"##dsrp6plumes{turn}", current, ["Near", "Far"], "Near with his head down, far with it up.");

    private static T? Choice<T>(string label, string id, T? current, string[] names, string? tooltip = null) where T : struct, Enum
        => SettingsGrid.Radios(label, id, current, Enum.GetValues<T>(), names, tooltip);
}
