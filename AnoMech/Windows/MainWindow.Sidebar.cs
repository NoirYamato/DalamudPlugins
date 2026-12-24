using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Look;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// The duties, on a pane of their own over the banner.
internal partial class MainWindow
{
    private const float SidebarSpan = 236f;
    private const float DutyHeight = 46f;

    internal bool ShowSidebar { get; set; } = true;

    // The scenario last picked in each duty, which picking the duty again goes back to.
    private readonly Dictionary<string, IScenario> _lastOfDuty = [];

    // What players call a duty where its capitals don't say it.
    private static readonly Dictionary<string, string> ShortNames = new()
    {
        ["The Unending Coil of Bahamut"] = "UCoB",
        ["The Weapon's Refrain"] = "UWU",
        ["Dragonsong's Reprise"] = "DSR",
        ["Futures Rewritten"] = "FRU",
        ["Dancing Mad"] = "DMU",
        ["The Final Verse (Quantum)"] = "TFV",
    };

    internal static string ShortName(Duty duty) => ShortNames.TryGetValue(duty.Name, out var known) ? known : string.Concat(duty.Name.Where(char.IsUpper));

    private static string KindLabel(ZoneKind kind) => kind switch
    {
        ZoneKind.Criterion => "Criterion",
        ZoneKind.Quantum => "Quantum",
        _ => "Ultimates",
    };

    // How far in the duties are, easing from 0 to 1 as they open and back as they close.
    private float _sidebarShown;

    // The room they take beside the page.
    private float SidebarWidth()
    {
        _sidebarShown = Motion.Ease(ImGui.GetID("sidebar-shown"), ShowSidebar, 18f);
        return MathF.Round(_sidebarShown * Px(SidebarSpan + Inset));
    }

    // The pane closes into its button: it narrows from the right, the duties going under its left edge, and fades as it
    // gets no wider than the button. It never leaves the window, whose edge would cut its words but not its blur.
    private void DrawSidebar(float width, Vector2 window)
    {
        var button = Px(ControlHeight);
        var pane = width - Px(Inset);
        if (pane > 1f)
        {
            var under = Px(SidebarSpan) - pane;
            var shown = Math.Clamp(pane / Px(80f), 0f, 1f);
            ImGui.SetCursorPos(Px(Inset, Inset));
            using var fading = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Vector2.Zero).Var(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * shown);
            ImGui.BeginChild("sidebar", new Vector2(pane, window.Y - Px(Inset) * 2f), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollWithMouse);
            var min = ImGui.GetWindowPos();
            Paint.Frost(min, min + ImGui.GetWindowSize(), Px(Radius - Inset), new Vector4(0.10f, 0.10f, 0.11f, 0.42f), shown);
            Paint.TextOnLine(Fonts.Strong, min.X - under + Px(13f), min.Y + Px(21f), Plugin.DisplayName, Text);
            DrawDuties(under, window);
            ImGui.EndChild();
        }
        ImGui.SetCursorPos(new Vector2(MathF.Max(Px(Inset + 7f), width - Px(7f) - button), Px(Inset + 7f)));
        using var bare = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("sidebar-button", new Vector2(button), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground);
        if (Ui.Round("sidebar", Icon.Sidebar)) ShowSidebar = !ShowSidebar;
        Ui.Tooltip(ShowSidebar ? "Hide the duties" : "Show the duties");
        ImGui.EndChild();
    }

    // `under`: how much of them the pane's left edge hides.
    private void DrawDuties(float under, Vector2 window)
    {
        var catalog = Plugin.Game.Catalog;
        var selected = _selectedScenario is { } picked ? catalog.DutyOf(picked) : null;
        ImGui.SetCursorPos(new Vector2(-under, Px(42f)));
        using (new StyleScope().Var(ImGuiStyleVar.WindowPadding, Px(7f, 0f)).Var(ImGuiStyleVar.ItemSpacing, Vector2.Zero))
        {
            ImGui.BeginChild("duties", new Vector2(Px(SidebarSpan), window.Y - Px(Inset * 2f + 42f + 28f)), false,
                ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar);
            ZoneKind? kind = null;
            foreach (var duty in catalog.Duties)
            {
                if (duty.Kind != kind)
                {
                    Ui.Gap(kind is null ? 2f : 12f);
                    kind = duty.Kind;
                    Paint.TextOnLine(Fonts.StrongCaption, ImGui.GetCursorScreenPos().X + Px(6f), ImGui.GetCursorScreenPos().Y + Px(11f), KindLabel(duty.Kind), Secondary);
                    ImGui.Dummy(new Vector2(1f, Px(24f)));
                }
                DrawDuty(duty, duty == selected);
            }
            Ui.ScrollThumb();
            ImGui.EndChild();
        }
        Paint.TextOnLine(Fonts.Caption, ImGui.GetWindowPos().X - under + Px(13f), ImGui.GetWindowPos().Y + ImGui.GetWindowSize().Y - Px(16f), VersionText, Secondary);
    }

    private void DrawDuty(Duty duty, bool selected)
    {
        var refusal = DutyRefusal(duty, selected);
        if (refusal is not null) ImGui.BeginDisabled();
        var clicked = ImGui.InvisibleButton(duty.Name, new Vector2(ImGui.GetContentRegionAvail().X, Px(DutyHeight)));
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var hover = Motion.Ease(Ui.LastId, ImGui.IsItemHovered(), 22f);
        var lit = Motion.Ease(Ui.LastId ^ 0x1b873593, selected);
        Paint.Box(min, max, new Vector4(1f, 1f, 1f, MathF.Max(0.07f * hover, 0.15f * lit)), Px(10f));
        var middle = (min.Y + max.Y) / 2f;
        Vector2 from = new(min.X + Px(6f), middle - Px(17f)), to = from + new Vector2(Px(34f));
        if (DutyArt.Of(duty.Rooms[0].TerritoryId) is { } art) Paint.Art(art, from, to, Px(8f), DutyArt.Focus(duty.Rooms[0].TerritoryId));
        else Paint.Box(from, to, Fill, Px(8f));
        Paint.Rim(from, to, Px(8f), 0.7f);
        var x = to.X + Px(10f);
        Paint.TextOnLine(Fonts.Strong, x, middle - Px(8.5f), ShortName(duty), Text);
        Paint.TextOnLine(Fonts.Caption, x, middle + Px(9f), duty.Name, Secondary, max.X - x - Px(6f));
        if (refusal is not null) ImGui.EndDisabled();
        if (refusal is not null) Ui.Tooltip(refusal);
        if (!clicked || selected) return;
        var last = _lastOfDuty.GetValueOrDefault(duty.Name);
        SelectScenario(last is not null && PickRefusal(last) is null ? last : Plugin.Game.Catalog.ScenariosOf(duty).First(scenario => PickRefusal(scenario) is null));
    }

    // Switching scenarios inside a loaded zone skips the zone reload, so another duty's would run on the wrong territory.
    private string? DutyRefusal(Duty duty, bool selected)
        => IsGuest ? "The host picks the scenario."
            : InSession && Plugin.Game.Catalog.ScenariosOf(duty).All(scenario => PickRefusal(scenario) is not null) ? "Nothing here supports multiplayer."
            : !selected && Plugin.Game.World.Map.IsInInstance ? "Leave the duty you're in to pick another."
            : null;
}
