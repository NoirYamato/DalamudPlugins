using System;
using System.Numerics;
using AnoMech.Look;
using Dalamud.Bindings.ImGui;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// The failure mark's stand-in when marks are turned off: without either, a failed mechanic nobody
// died to is easy to miss mid-fight.
internal sealed class FailureBanner : GlassWindow, IDisposable
{
    private const float HoldSeconds = 3f;
    private const float FadeSeconds = 1f;

    private string reason = "";
    private DateTime shownAt;

    public FailureBanner()
        : base("##NoirMechFailureBanner", 24f, new Vector2(16f, 12f),
            ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.AlwaysAutoResize)
    {
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        Plugin.Game.MechanicFailed += OnMechanicFailed;
    }

    public void Dispose() => Plugin.Game.MechanicFailed -= OnMechanicFailed;

    private void OnMechanicFailed(string failure)
    {
        if (Plugin.Config.EnableMechanicResultMarks) return;
        reason = failure;
        shownAt = DateTime.UtcNow;
        IsOpen = true;
    }

    public override void PreDraw()
    {
        base.PreDraw();
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.Pos + new Vector2(viewport.Size.X * 0.5f, viewport.Size.Y * 0.3f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        var age = (float)(DateTime.UtcNow - shownAt).TotalSeconds;
        if (age > HoldSeconds + FadeSeconds) IsOpen = false;
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, Math.Clamp(1f - (age - HoldSeconds) / FadeSeconds, 0.01f, 1f));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar();
        base.PostDraw();
    }

    protected override void DrawContent()
    {
        const string title = "Mechanic failed";
        var caption = Fonts.For(reason, Fonts.Caption);
        var from = ImGui.GetCursorScreenPos();
        var text = MathF.Max(Fonts.Strong.Measure(title).X, caption.Measure(reason).X);
        var middle = from.Y + Px(18f);
        Paint.Disc(new Vector2(from.X + Px(18f), middle), Px(17f), Red);
        Paint.Glyph(Icon.Close, new Vector2(from.X + Px(18f), middle), 17f, new Vector4(1f));
        var x = from.X + Px(48f);
        Paint.TextOnLine(Fonts.Strong, x, middle - Px(9f), title, new Vector4(1f));
        Paint.TextOnLine(caption, x, middle + Px(9f), reason, Text.Alpha(0.8f));
        ImGui.Dummy(new Vector2(Px(48f + 8f) + text, Px(36f)));
    }
}
