using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using static AnoMech.Look.Theme;

namespace AnoMech.Look;

// What the controls and windows are drawn with. Colours go through ImGui's, so a disabled or fading item dims as a whole.
internal static unsafe class Paint
{
    private static ImDrawListPtr List => ImGui.GetWindowDrawList();

    private static uint Ink(Vector4 color) => ImGui.GetColorU32(color);

    public static void Box(Vector2 min, Vector2 max, Vector4 color, float radius = 0f, ImDrawFlags corners = ImDrawFlags.None)
        => List.AddRectFilled(min, max, Ink(color), MathF.Min(radius, (max.Y - min.Y) / 2f), corners);

    public static void Outline(Vector2 min, Vector2 max, Vector4 color, float radius = 0f, float thickness = 1f)
        => List.AddRect(min + new Vector2(0.5f), max - new Vector2(0.5f), Ink(color), MathF.Min(radius, (max.Y - min.Y) / 2f), ImDrawFlags.None, thickness);

    public static void Disc(Vector2 center, float radius, Vector4 color) => List.AddCircleFilled(center, radius, Ink(color), 32);

    public static void Line(Vector2 from, Vector2 to, Vector4 color) => List.AddLine(from, to, Ink(color), 1f);

    // An outline lit from above, as light falls on a pane's edge.
    public static void Rim(Vector2 min, Vector2 max, float radius, float strength = 1f)
    {
        var list = List;
        var from = list.VtxBuffer.Size;
        Outline(min, max, new Vector4(1f), radius);
        Shade(list, from, min.Y, min.Y + MathF.Max((max.Y - min.Y) * 0.5f, 1f), 0.26f * strength, 0.09f * strength);
    }

    // Vertices drawn since `from`, their alpha running from `top` to `bottom` between the two heights.
    private static void Shade(ImDrawListPtr list, int from, float topY, float bottomY, float top, float bottom)
    {
        for (var i = from; i < list.VtxBuffer.Size; i++)
        {
            ref var vertex = ref list.VtxBuffer.Data[i];
            var along = Math.Clamp((vertex.Pos.Y - topY) / MathF.Max(bottomY - topY, 1f), 0f, 1f);
            var alpha = (vertex.Col >> 24) * float.Lerp(top, bottom, along);
            vertex.Col = (vertex.Col & 0x00FFFFFF) | ((uint)alpha << 24);
        }
    }

    // A soft shadow on what lies round a pane, none under it: rings that share their edges, so no seam shows between them.
    public static void Shadow(Vector2 min, Vector2 max, float radius, float reach = 30f, float strength = 0.34f)
    {
        const int rings = 7;
        const int cornerPoints = 9;
        const int around = cornerPoints * 4;
        var list = List;
        var viewport = ImGui.GetMainViewport();
        list.PushClipRect(viewport.Pos, viewport.Pos + viewport.Size, false);
        ReadOnlySpan<Vector2> corners = [new(max.X - radius, min.Y + radius), max - new Vector2(radius), new(min.X + radius, max.Y - radius), min + new Vector2(radius)];
        var white = ImGui.GetFontTexUvWhitePixel();
        list.PrimReserve((rings - 1) * around * 6, rings * around);
        var first = list.Handle->VtxCurrentIdx;
        for (var ring = 0; ring < rings; ring++)
        {
            var along = ring / (rings - 1f);
            var fade = (1f - along) * (1f - along);
            var ink = Ink(new Vector4(0f, 0f, 0f, strength * fade));
            var spread = radius + Px(reach) * along;
            var drop = new Vector2(0f, Px(reach) * 0.22f * along);
            for (var point = 0; point < around; point++)
            {
                var angle = (point / cornerPoints * 90f + point % cornerPoints * (90f / (cornerPoints - 1)) - 90f) * MathF.PI / 180f;
                list.PrimWriteVtx(corners[point / cornerPoints] + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread + drop, white, ink);
            }
        }
        for (var ring = 0; ring < rings - 1; ring++)
            for (var point = 0; point < around; point++)
            {
                var here = first + (uint)(ring * around + point);
                var next = first + (uint)(ring * around + (point + 1) % around);
                foreach (var index in (ReadOnlySpan<uint>)[here, next, next + around, here, next + around, here + around]) list.PrimWriteIdx((ushort)index);
            }
        list.PopClipRect();
    }

    // The current window as a pane of glass: what lies behind it blurred and darkened, and its shadow. Its edge is drawn
    // last (Rim), over what the pane holds.
    public static void Pane(float radius)
    {
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        // The blur knows nothing of the style's alpha.
        var shown = ImGui.GetStyle().Alpha;
        if (ImGuiHelpers.CheckIsWindowOnMainViewport())
            ImGuiHelpers.PrependBlurBehind(List, min, max, 7.5f * shown, radius, new Vector4(0.05f, 0.05f, 0.06f, 0.35f * shown), new Vector4(0.13f, 0.13f, 0.14f, 0.45f * shown), 0.08f * shown);
        Shadow(min, max, radius);
    }

    public static void PaneRim(float radius)
    {
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        List.PushClipRect(min, max, false);
        Rim(min, max, radius);
        List.PopClipRect();
    }

    // Black under words on a picture, its strength running from `top` to `bottom`.
    public static void Scrim(Vector2 min, Vector2 max, float top, float bottom)
    {
        if (max.Y <= min.Y) return;
        uint above = Ink(new Vector4(0f, 0f, 0f, top)), below = Ink(new Vector4(0f, 0f, 0f, bottom));
        List.AddRectFilledMultiColor(min, max, above, above, below, below);
    }

    // Glass over what this window has already drawn. It has to lie within the window: the blur, unlike the rest, isn't clipped.
    public static void Frost(Vector2 min, Vector2 max, float radius, Vector4 tint, float shown = 1f)
    {
        radius = MathF.Min(radius, MathF.Min(max.X - min.X, max.Y - min.Y) / 2f);
        if (shown > 0f && ImGuiHelpers.CheckIsWindowOnMainViewport())
            ImGuiHelpers.AddBlurBehind(List, min, max, 6f * shown, radius, new Vector4(0.05f, 0.05f, 0.06f, 0.30f * shown), new Vector4(0.12f, 0.12f, 0.13f, 0.40f * shown), 0.05f * shown);
        Box(min, max, tint, radius);
        Rim(min, max, radius, 0.55f);
    }

    public static void Text(IFontHandle font, Vector2 at, string text, Vector4 color)
    {
        using (font.Push()) List.AddText(new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), Ink(color), text);
    }

    // `text` cut with an ellipsis to `width`, centred on the line `middle`. Returns the width drawn.
    public static float TextOnLine(IFontHandle font, float x, float middle, string text, Vector4 color, float width = float.MaxValue)
    {
        using (font.Push())
        {
            var size = ImGui.CalcTextSize(text);
            if (size.X > width)
            {
                var kept = text.Length;
                while (kept > 0 && ImGui.CalcTextSize(string.Concat(text.AsSpan(0, kept).TrimEnd(), "…")).X > width) kept--;
                text = string.Concat(text.AsSpan(0, kept).TrimEnd(), "…");
                size = ImGui.CalcTextSize(text);
            }
            List.AddText(new Vector2(MathF.Round(x), MathF.Round(middle - size.Y / 2f)), Ink(color), text);
            return size.X;
        }
    }

    // `text` on as many lines as it takes to keep to `width`.
    public static void Wrapped(IFontHandle font, Vector2 at, string text, Vector4 color, float width)
    {
        using (font.Push()) List.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), Ink(color), text, width);
    }

    public static void TextCentered(IFontHandle font, Vector2 center, string text, Vector4 color)
    {
        using (font.Push())
        {
            var size = ImGui.CalcTextSize(text);
            List.AddText(new Vector2(MathF.Round(center.X - size.X / 2f), MathF.Round(center.Y - size.Y / 2f)), Ink(color), text);
        }
    }

    // Centred by the glyph's own box, since the icons' advances differ from what they draw.
    public static void Glyph(FontAwesomeIcon icon, Vector2 center, float size, Vector4 color)
    {
        using (Fonts.Glyphs.Push())
        {
            var font = ImGui.GetFont();
            ref var glyph = ref *font.FindGlyph(icon.ToIconChar());
            var scale = Px(size) / font.FontSize;
            var middle = new Vector2(glyph.X0 + glyph.X1, glyph.Y0 + glyph.Y1) / 2f * scale;
            List.AddText(font, Px(size), center - middle, Ink(color), icon.ToIconString());
        }
    }

    // `art` filling the box, cut to its shape around `focus` (0 to 1 across the art).
    public static void Art(IDalamudTextureWrap art, Vector2 min, Vector2 max, float radius, Vector2 focus, float alpha = 1f, ImDrawFlags corners = ImDrawFlags.None)
    {
        var (from, to) = Cut(art, max - min, focus);
        List.AddImageRounded(art.Handle, min, max, from, to, Ink(new Vector4(1f, 1f, 1f, alpha)), radius, corners);
    }

    // `art` across the top of a pane, fading into it.
    public static void ArtFading(IDalamudTextureWrap art, Vector2 min, Vector2 max, float radius, Vector2 focus, float holds, float alpha = 1f)
    {
        const int strips = 24;
        var list = List;
        var (from, to) = Cut(art, max - min, focus);
        var white = Ink(new Vector4(1f, 1f, 1f, alpha));
        for (var i = 0; i < strips; i++)
        {
            float top = (float)i / strips, bottom = (float)(i + 1) / strips;
            var stripMin = new Vector2(min.X, MathF.Round(float.Lerp(min.Y, max.Y, top)));
            var stripMax = new Vector2(max.X, MathF.Round(float.Lerp(min.Y, max.Y, bottom)));
            var first = list.VtxBuffer.Size;
            Vector2 uvMin = new(from.X, float.Lerp(from.Y, to.Y, top)), uvMax = new(to.X, float.Lerp(from.Y, to.Y, bottom));
            if (stripMin.Y < min.Y + radius) CornerStrip(list, art, stripMin, stripMax, uvMin, uvMax, white, min, max, radius);
            else list.AddImage(art.Handle, stripMin, stripMax, uvMin, uvMax, white);
            Shade(list, first, stripMin.Y, stripMax.Y, Fade(top, holds), Fade(bottom, holds));
        }
    }

    private static float Fade(float along, float holds)
    {
        var rest = Math.Clamp((along - holds) / (1f - holds), 0f, 1f);
        return 1f - rest * rest * (3f - 2f * rest);
    }

    // A strip narrowed line by line to a pane's rounded top corners.
    private static void CornerStrip(ImDrawListPtr list, IDalamudTextureWrap art, Vector2 min, Vector2 max, Vector2 uvMin, Vector2 uvMax, uint color,
        Vector2 paneMin, Vector2 paneMax, float radius)
    {
        for (var y = min.Y; y < max.Y; y++)
        {
            var up = MathF.Max(0f, radius - (y + 0.5f - paneMin.Y));
            var inset = radius - MathF.Sqrt(MathF.Max(0f, radius * radius - up * up));
            float left = paneMin.X + inset, right = paneMax.X - inset;
            float U(float x) => float.Lerp(uvMin.X, uvMax.X, (x - min.X) / (max.X - min.X));
            float V(float at) => float.Lerp(uvMin.Y, uvMax.Y, (at - min.Y) / (max.Y - min.Y));
            list.AddImage(art.Handle, new Vector2(left, y), new Vector2(right, y + 1f), new Vector2(U(left), V(y)), new Vector2(U(right), V(y + 1f)), color);
        }
    }

    // The duty banners fade out over their last few pixels, which are left out.
    private static (Vector2 From, Vector2 To) Cut(IDalamudTextureWrap art, Vector2 box, Vector2 focus)
    {
        var edge = new Vector2(0.024f * art.Height / art.Width * 3.1f, 0.075f);
        var whole = new Vector2(art.Width, art.Height) * (Vector2.One - edge * 2f);
        var scale = MathF.Max(box.X / whole.X, box.Y / whole.Y);
        var shown = box / scale / new Vector2(art.Width, art.Height);
        var from = Vector2.Clamp(focus - shown / 2f, edge, Vector2.One - edge - shown);
        return (from, from + shown);
    }
}
