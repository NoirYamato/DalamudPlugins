using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Umad;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

public sealed class DsrP5KingThordanSettingsWindow
{
    private static readonly string[] PartLabels =
        ["His arrival", "Wrath of the Heavens", "Quaga and busters", "Death of the Heavens", "Doom and symbols", "Meteors", "Second busters"];

    private static readonly string[] Cardinals = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] Compass = ["Auto", "North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];
    private static readonly string[] Eyes = ["Auto", "Across from Thordan", "45° clockwise of that", "45° counterclockwise of that"];
    private static readonly string[] TankPlans = ["Invulnerability", "Swap"];
    private static readonly string[] LimitBreaks = ["Caster", "Physical ranged"];
    private static readonly string[] Jobs =
        ["Ser Ignasse's tether", "Ser Vellguine's tether", "Blue marker", "Cauterize marker", "Liquid Heaven", "Nothing"];
    private static readonly string[] Symbols = ["Circle", "Triangle", "Square", "Cross"];
    private static readonly string[] Places = ["1 (west)", "2", "3", "4", "5", "6", "7", "8 (east)"];

    public DsrP5KingThordanStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, DsrP5KingThordanParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp5king"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp5start", Overrides.StartFrom, DsrP5KingThordanParts.All, PartLabels,
                "His arrival plays the whole phase. A later start puts him, his knights and dragons, the party, the puddles, the Eye, the statuses and "
                + "the limit break gauge where the fight has them by then. Quaga and busters begins as the first Ancient Quaga goes up, Doom and "
                + "symbols just before the symbols, Meteors just before the Meteor Circles, and Second busters as he comes back from them.");
            SettingsGrid.Section("Wrath of the Heavens");
            HowToTellWhoHasNoMarker();
            Overrides.Vedrfolnir = UmadSettings.Pick("Vedrfolnir lands:", "##dsrp5vedrfolnir", Overrides.Vedrfolnir, Cardinals,
                "Where he dives from. The party calls that north for all of Wrath of the Heavens.");
            Overrides.GrinnauxNearVedrfolnir = UmadSettings.Either("Ser Grinnaux:", "##dsrp5grinnaux", Overrides.GrinnauxNearVedrfolnir,
                "Vedrfolnir's side", "Far side", "The side whose half stays free of both Cauterizes, and where his Empty Dimension leaves its hole.");
            SettingsGrid.Section("Death of the Heavens");
            Overrides.Darkscale = UmadSettings.Pick("Darkscale lands:", "##dsrp5darkscale", Overrides.Darkscale, Cardinals,
                "Where his Cauterize comes from; the other three dive round him the same way every time.");
            Overrides.GuerriqueNearDarkscale = UmadSettings.Either("Ser Guerrique lands:", "##dsrp5guerrique", Overrides.GuerriqueNearDarkscale,
                "Darkscale's side", "Far side", "The party calls his side north for all of Death of the Heavens.");
            Overrides.Thordan = UmadSettings.Pick("King Thordan lands:", "##dsrp5thordan", Overrides.Thordan, Compass,
                "Where The Dragon's Gaze comes from.");
            Overrides.Eye = UmadSettings.Pick("The Dragon's Eye:", "##dsrp5eye", Overrides.Eye, Eyes, "Where the second gaze comes from.");
            SettingsGrid.Section("The party");
            Overrides.TankPlan = Pick("Heavenly Heel:", "##dsrp5tanks", Overrides.TankPlan, TankPlans,
                "Invulnerability: whoever takes the first Heavenly Heel takes the three Ascalon's Mights after it too, under an invulnerability. "
                + "Swap: the other tank provokes between Heavenly Heel and the first of them. A human tank may play either way. "
                + "After the meteors it is a swap on both: the tank he is not on provokes once the second Heavenly Heel has landed.");
            Overrides.MeteorLimitBreak = Pick("Meteor limit break:", "##dsrp5lb", Overrides.MeteorLimitBreak, LimitBreaks,
                "Who presses limit break 3 on the north three Meteor Circles. The physical ranged does too when the caster is dead.");
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static void HowToTellWhoHasNoMarker()
    {
        SettingsGrid.Row("Without a marker:");
        ImGui.TextDisabled("Altar Flare follows one of the four with a tether or\na marker: whoever its first circle comes up under.\n"
            + "Liquid Heaven drops on one of the four without:\nwhoever its first puddle shows under. Both walk on.");
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) ResetPerPlayer();
        if (SettingsGrid.Begin("##dsrp5kingplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp5seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Wrath set:", Overrides.WrathJob);
            SettingsGrid.ForcedRecapRow("Thunderstruck set:", Overrides.Thunderstruck);
            SettingsGrid.ForcedRecapRow("Altar Flare set:", Overrides.AltarFlare);
            SettingsGrid.ForcedRecapRow("Doom set:", Overrides.Doomed);
            SettingsGrid.ForcedRecapRow("Symbols set:", Overrides.Symbol);
            SettingsGrid.ForcedRecapRow("Line set:", Overrides.LinePlace);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        PlayerPick("job in Wrath:", "##dsrp5job", Overrides.WrathJob, Enum.GetValues<DsrP5WrathJob>(), Jobs,
            "The two Spiral Pierce tethers, Skyward Leap's blue marker, the Cauterize marker, or the one Liquid Heaven drops on, which has no marker.");
        PlayerPick("Thunderstruck:", "##dsrp5struck", Overrides.Thunderstruck, [true, false], ["Yes", "No"],
            "Two of the eight, whatever else they have.");
        PlayerPick("Altar Flare:", "##dsrp5altar", Overrides.AltarFlare, [true, false], ["Yes", "No"],
            "One of the four with a tether or a marker, never one who is Thunderstruck. The fight doesn't mark them.");
        PlayerPick("Doom:", "##dsrp5doom", Overrides.Doomed, [true, false], ["Yes", "No"], "Four of the eight.");
        PlayerPick("symbol:", "##dsrp5symbol", Overrides.Symbol,
            [PlaystationMarker.Circle, PlaystationMarker.Triangle, PlaystationMarker.Square, PlaystationMarker.Cross], Symbols,
            "Circles go to the two Dooms standing farthest apart and crosses to two without Doom; a triangle and a square each join one of either.");
        PlayerPick("place in the line:", "##dsrp5place", Overrides.LinePlace, [1, 2, 3, 4, 5, 6, 7, 8], Places,
            "Where you stand in Death of the Heavens' line, taking Ser Guerrique as north. Auto: H1 R1 M1 MT OT M2 R2 H2 from west to east, "
            + "one place further in for a healer set to a Doom with a triangle or a square; the bots fill the places you leave.");
    }

    private void PlayerPick<T>(string label, string id, PerRoleSetting<T> setting, T[] values, string[] labels, string tooltip) where T : struct
    {
        SettingsGrid.PlayerRow(label);
        var index = setting.Effective(editingSeat) is { } picked ? Array.IndexOf(values, picked) + 1 : 0;
        SettingsGrid.ItemWidth(160);
        string[] choices = ["Auto", .. labels];
        if (ImGui.Combo(id, ref index, choices, choices.Length)) setting.Set(editingSeat, index <= 0 ? null : values[index - 1]);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
    }

    private static T Pick<T>(string label, string id, T current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = Convert.ToInt32(current);
        SettingsGrid.ItemWidth(160);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? (T)Enum.ToObject(typeof(T), index) : current;
    }

    private void ResetAll()
    {
        Overrides.StartFrom = null;
        Overrides.Vedrfolnir = null;
        Overrides.GrinnauxNearVedrfolnir = null;
        Overrides.Darkscale = null;
        Overrides.GuerriqueNearDarkscale = null;
        Overrides.Thordan = null;
        Overrides.Eye = null;
        Overrides.TankPlan = DsrP5TankPlan.Invulnerability;
        Overrides.MeteorLimitBreak = DsrP5MeteorLimitBreak.Caster;
    }

    private IPerRoleSetting[] PerPlayer =>
        [Overrides.WrathJob, Overrides.Thunderstruck, Overrides.AltarFlare, Overrides.Doomed, Overrides.Symbol, Overrides.LinePlace];

    private void ResetPerPlayer()
    {
        foreach (var setting in PerPlayer) setting.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.WrathJob.Mine = null;
        Overrides.Thunderstruck.Mine = null;
        Overrides.AltarFlare.Mine = null;
        Overrides.Doomed.Mine = null;
        Overrides.Symbol.Mine = null;
        Overrides.LinePlace.Mine = null;
    }
}
