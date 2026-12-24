using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace AnoMech.Look;

// A window that is one pane of glass: no title bar, dragged by any part of it that isn't a control.
internal abstract class GlassWindow : Window
{
    private readonly float radius;
    private readonly Vector2 padding;
    private bool offTheGame;
    private StyleScope? frame;
    private IDisposable? font;

    protected GlassWindow(string name, float radius, Vector2 padding, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
        : base(name, flags | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoDocking
                     | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.radius = radius;
        this.padding = padding;
        // The pane blurs what is behind it itself, and its title bar's menu, the way back from these two, isn't there.
        AllowBackgroundBlur = false;
        AllowPinning = false;
        AllowClickthrough = false;
    }

    public override void PreDraw()
    {
        frame = Theme.Window(radius, Theme.Px(padding.X, padding.Y), offTheGame ? Theme.Solid : Theme.Glass);
        font = Fonts.Body.Push();
    }

    public sealed override void Draw()
    {
        offTheGame = !ImGuiHelpers.CheckIsWindowOnMainViewport();
        Paint.Pane(Theme.Px(radius));
        var window = ImGuiP.GetCurrentWindow();
        try
        {
            using (Theme.Content()) DrawContent();
        }
        catch
        {
            CloseWhatIsOpen(window);
            throw;
        }
        Paint.PaneRim(Theme.Px(radius));
    }

    // Dalamud keeps a window that threw to its error page, but knows nothing of the children and the dimming left open in
    // it, which every other plugin's windows would be drawn in from then on.
    private static unsafe void CloseWhatIsOpen(ImGuiWindowPtr window)
    {
        while (ImGuiP.GetCurrentWindow().Handle != window.Handle)
        {
            ImGuiP.ErrorCheckEndWindowRecover(null);
            if ((ImGuiP.GetCurrentWindow().Flags & ImGuiWindowFlags.ChildWindow) != 0) ImGui.EndChild();
            else ImGui.End();
        }
        ImGuiP.ErrorCheckEndWindowRecover(null);
    }

    protected abstract void DrawContent();

    public override void PostDraw()
    {
        font?.Dispose();
        frame?.Dispose();
        font = frame = null;
    }
}
