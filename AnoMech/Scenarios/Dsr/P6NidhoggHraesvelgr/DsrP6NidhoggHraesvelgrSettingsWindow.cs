using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

public sealed class DsrP6NidhoggHraesvelgrSettingsWindow
{
    private static readonly string[] PartLabels =
        ["Wyrmsbreath 1", "Akh Afah and Hallowed Wings", "Wroth Flames", "Akh Afah 2", "Wyrmsbreath 2"];
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public DsrP6NidhoggHraesvelgrStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrP6NidhoggHraesvelgrParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (!SettingsGrid.Begin("##dsrp6dragons")) return;
        Overrides.StartFrom = StartFromSetting.Row("##dsrp6start", Overrides.StartFrom, DsrP6NidhoggHraesvelgrParts.All, PartLabels,
            "Wyrmsbreath 1 plays the whole phase, from the dragons' arrival to both falling. A later start has both in place at "
            + "the health the fight has them at, and Mortal Vow and Mortal Atonement on whoever would carry them by then.");

        SettingsGrid.Section("Wyrmsbreath 1");
        Glow("dsrp6glow1", Overrides.FirstGlow, v => Overrides.FirstGlow = v);
        if (solo) Tether("dsrp6tether1", Overrides.FirstTether);

        SettingsGrid.Section("Mortal Vow and Akh Afah 1");
        Seat("First Mortal Vow:", "dsrp6vow", Dps, Overrides.FirstMortalVow, v => Overrides.FirstMortalVow = v,
            "The DPS it lands on. LPDU passes it on to a tank, the other tank, M1 (M2 if M1 had it) and the caster.");
        AkhAfah("1", Overrides.FirstNidhoggStack, v => Overrides.FirstNidhoggStack = v, Overrides.FirstHealthLead, v => Overrides.FirstHealthLead = v);

        SettingsGrid.Section("Hallowed Wings 1");
        Wings("1", Overrides.FirstWing, v => Overrides.FirstWing = v, Overrides.FirstPlumes, v => Overrides.FirstPlumes = v);
        Choice("Nidhogg dives:", "dsrp6dive1", Overrides.NidhoggDives, v => Overrides.NidhoggDives = v, ["West", "East"], "The half his Cauterize takes.");
        Choice("Nidhogg from:", "dsrp6from1", Overrides.NidhoggDivesFrom, v => Overrides.NidhoggDivesFrom = v, ["North", "South"]);

        SettingsGrid.Section("Wroth Flames");
        if (solo) Flame("dsrp6flame");
        Orbs();
        Choice("Hraesvelgr dives:", "dsrp6lane", Overrides.HraesvelgrDives, v => Overrides.HraesvelgrDives = v, ["West", "Centre", "East"],
            "The party starts Akh Morn against the west wall, or the east one when he dives down the west.");
        Choice("Hraesvelgr from:", "dsrp6from2", Overrides.HraesvelgrDivesFrom, v => Overrides.HraesvelgrDivesFrom = v, ["North", "South"]);
        Choice("Nidhogg:", "dsrp6band1", Overrides.FirstBand, v => Overrides.FirstBand = v, ["Hot Tail", "Hot Wing"]);

        SettingsGrid.Section("Akh Afah 2");
        AkhAfah("2", Overrides.SecondNidhoggStack, v => Overrides.SecondNidhoggStack = v, Overrides.SecondHealthLead, v => Overrides.SecondHealthLead = v);

        SettingsGrid.Section("Hallowed Wings 2");
        Wings("2", Overrides.SecondWing, v => Overrides.SecondWing = v, Overrides.SecondPlumes, v => Overrides.SecondPlumes = v);
        Choice("Nidhogg:", "dsrp6band2", Overrides.SecondBand, v => Overrides.SecondBand = v, ["Hot Tail", "Hot Wing"]);

        SettingsGrid.Section("Wyrmsbreath 2");
        Glow("dsrp6glow2", Overrides.SecondGlow, v => Overrides.SecondGlow = v);
        if (solo) Tether("dsrp6tether2", Overrides.SecondTether);
        Choice("Nidhogg dives last:", "dsrp6last", Overrides.NidhoggDivesLast, v => Overrides.NidhoggDivesLast = v, ["West", "East"],
            "The half his last Cauterize takes; Hraesvelgr takes the other. Freezing goes under Nidhogg, Boiling under Hraesvelgr.");
        SettingsGrid.End();
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstTether.Clear();
            Overrides.SecondTether.Clear();
            Overrides.Flame.Clear();
        }
        if (SettingsGrid.Begin("##dsrp6dragonsplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp6seat", editingSeat);
            SettingsGrid.Section("Wyrmsbreath 1");
            Tether("dsrp6tether1", Overrides.FirstTether);
            SettingsGrid.Section("Wroth Flames");
            Flame("dsrp6flame");
            SettingsGrid.Section("Wyrmsbreath 2");
            Tether("dsrp6tether2", Overrides.SecondTether);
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

    private static void Glow(string id, DsrP6Glow? current, Action<DsrP6Glow?> set)
        => Choice("Mouths glowing:", id, current, set, ["Both", "Nidhogg's", "Hraesvelgr's"],
            "Both: the tanks share an orb from each. One: that dragon breathes straight ahead and the other's tank takes a blast away from everyone.");

    private void Tether(string id, PerRoleSetting<DsrP6Breath> setting)
        => PlayerChoice("tether:", id, setting, ["Fire", "Ice"], "Fire from Nidhogg, ice from Hraesvelgr. Tanks get neither.");

    private void Flame(string id) => PlayerChoice("flames:", id, Overrides.Flame, ["Spreading", "Entangled", "None"]);

    private static void AkhAfah(string turn, PartyRole? stack, Action<PartyRole?> setStack, DsrP6HealthLead? lead, Action<DsrP6HealthLead?> setLead)
    {
        Seat("Nidhogg's stack:", $"dsrp6stack{turn}", Healers, stack, setStack, "The healer Nidhogg's Akh Afah goes to; Hraesvelgr's goes to the other.");
        Choice("Health tether:", $"dsrp6lead{turn}", lead, setLead, ["None", "Hit Nidhogg", "Hit Hraesvelgr"],
            "The tether between the dragons during Akh Afah: dark says Nidhogg has too much health, light Hraesvelgr. It shows and never fails a run.");
    }

    private static void Wings(string turn, DsrP6Half? wing, Action<DsrP6Half?> setWing, DsrP6Plumes? plumes, Action<DsrP6Plumes?> setPlumes)
    {
        Choice("Half struck:", $"dsrp6wing{turn}", wing, setWing, ["North", "South"], "His right wing strikes the north half, his left the south.");
        Choice("Plumes:", $"dsrp6plumes{turn}", plumes, setPlumes, ["Near", "Far"], "Near with his head down, far with it up.");
    }

    private static void Seat(string label, string id, PartyRole[] seats, PartyRole? current, Action<PartyRole?> set, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        foreach (var seat in seats)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(seat)}##{id}", current == seat)) set(seat);
        }
    }

    private void Orbs()
    {
        SettingsGrid.Row("Second orbs:");
        if (ImGui.RadioButton("Auto##dsrp6orbs", Overrides.SecondWave == null)) Overrides.SecondWave = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The corner the second wave comes in; the third comes in the opposite one.");
        foreach (var corner in Direction.Intercardinal)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{corner.Name()}##dsrp6orbs", Overrides.SecondWave == corner)) Overrides.SecondWave = corner;
        }
    }

    private static void Choice<T>(string label, string id, T? current, Action<T?> set, string[] names, string? tooltip = null) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        Options(id, current, set, names, tooltip);
    }

    private void PlayerChoice<T>(string label, string id, PerRoleSetting<T> setting, string[] names, string? tooltip = null) where T : struct, Enum
    {
        SettingsGrid.PlayerRow(label);
        Options(id, setting.Effective(editingSeat), v => setting.Set(editingSeat, v), names, tooltip);
    }

    private static void Options<T>(string id, T? current, Action<T?> set, string[] names, string? tooltip) where T : struct, Enum
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        if (tooltip is not null && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        var values = Enum.GetValues<T>();
        for (var i = 0; i < values.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{names[i]}##{id}", current is { } picked && picked.Equals(values[i]))) set(values[i]);
        }
    }
}
