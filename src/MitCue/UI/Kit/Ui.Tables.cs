using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace MitCue.UI.Kit;

/// <summary>The parts of a table: its header and its rows. The cells are drawn by the page.</summary>
internal sealed partial class Ui
{
    /// <summary>The header of a table in a flush <see cref="Card"/>.</summary>
    /// <param name="start">Screen pixels before the first column.</param>
    /// <param name="columns">Each column's name, and where it starts after <paramref name="start"/>.</param>
    /// <param name="first">The header is the first thing in the card, so its corners are the card's.</param>
    public void TableHeader(float start, ReadOnlySpan<(string Name, float X)> columns, bool first = false)
    {
        var at = ImGui.GetCursorScreenPos();
        var size = new Vector2(this.Width, this.S(Sizes.Control));
        ImGui.GetWindowDrawList().AddRectFilled(at, at + size, U32(this.Colors.SurfaceSunken), first ? this.S(Radius.X200) : 0, ImDrawFlags.RoundCornersTop);
        foreach (var (name, x) in columns)
            this.TextAt(at + new Vector2(start + x, this.S(Space.X150)), name, TextStyle.Label, this.Colors.Ink);
        ImGui.Dummy(size);
    }

    /// <summary>
    /// A row that can be chosen: its whole area is the target, and controls drawn on it afterwards still get their clicks.
    /// Put the cursor back at the row's top left corner to draw its cells.
    /// </summary>
    /// <returns>True when pressed.</returns>
    public bool TableRow(string id, Vector2 size, bool selected)
    {
        var at = ImGui.GetCursorScreenPos();
        var pressed = this.Hit(id, size, out var item, out var hovered);
        ImGui.SetItemAllowOverlap();
        var list = ImGui.GetWindowDrawList();
        var max = at + size;
        if (selected || hovered)
            list.AddRectFilled(at, max, U32(selected ? this.Colors.AccentTint : this.Colors.SurfaceSunken));
        if (selected)
            list.AddRectFilled(at, new Vector2(at.X + this.Stroke(3), max.Y), U32(this.Colors.Accent));
        list.AddRectFilled(new Vector2(at.X, max.Y - this.Stroke()), max, U32(this.Colors.Separator));
        this.FocusRing(item, at, max, 0, -2);
        ImGui.SetCursorScreenPos(at);
        return pressed;
    }
}
