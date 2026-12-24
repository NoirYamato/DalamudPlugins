using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Tests;

// Draws ImGui's draw data onto an image the way Dalamud's renderer does on the game's back buffer: textured triangles
// under each command's clip rect, and the blur Dalamud draws behind a window.
internal sealed unsafe class PreviewRasterizer(PreviewImage target, IReadOnlyList<PreviewImage> textures)
{
    private const nint BlurCallback = -1;

    // Dalamud's, read where it wrote it.
#pragma warning disable CS0649
    private struct Blur
    {
        public float Strength;
        public float Rounding;
        public Vector4 Tint;
        public Vector4 Luminosity;
        public float Noise;
    }
#pragma warning restore CS0649

    // Dalamud blurs the whole of the box it is given, whatever the window clips.
    public static List<string> BlursPastTheirWindow(ImDrawDataPtr data)
    {
        var spills = new List<string>();
        for (var l = 0; l < data.CmdListsCount; l++)
        {
            ref var list = ref *data.CmdLists[l];
            for (var c = 0; c < list.CmdBuffer.Size; c++)
            {
                ref var command = ref list.CmdBuffer.Data[c];
                if ((nint)command.UserCallback != BlurCallback) continue;
                var window = ImGuiP.FindWindowByName(list.OwnerName).RootWindow;
                Vector2 min = window.Pos, max = window.Pos + window.Size;
                var box = command.ClipRect;
                if (box.X < min.X - 0.5f || box.Y < min.Y - 0.5f || box.Z > max.X + 0.5f || box.W > max.Y + 0.5f)
                    spills.Add($"A blur of {System.Runtime.InteropServices.Marshal.PtrToStringUTF8((nint)list.OwnerName)} runs past its window: {box} beyond {min} to {max}");
            }
        }
        return spills;
    }

    public void Draw(ImDrawDataPtr data)
    {
        for (var l = 0; l < data.CmdListsCount; l++)
        {
            ref var list = ref *data.CmdLists[l];
            for (var c = 0; c < list.CmdBuffer.Size; c++)
            {
                ref var command = ref list.CmdBuffer.Data[c];
                if (command.UserCallback != null)
                {
                    if ((nint)command.UserCallback == BlurCallback) DrawBlur(command.ClipRect, *(Blur*)command.UserCallbackData);
                    continue;
                }
                var texture = textures[(int)command.TextureId.Handle];
                var vertices = list.VtxBuffer.Data + command.VtxOffset;
                var indices = list.IdxBuffer.Data + command.IdxOffset;
                for (var i = 0; i + 2 < command.ElemCount; i += 3)
                    Triangle(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]], command.ClipRect, texture);
            }
        }
    }

    private static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

    private static bool IsTopLeft(Vector2 a, Vector2 b) => a.Y == b.Y ? b.X > a.X : b.Y < a.Y;

    private static Vector4 Color(uint packed)
        => new Vector4(packed & 0xFF, (packed >> 8) & 0xFF, (packed >> 16) & 0xFF, packed >> 24) / 255f;

    private void Triangle(in ImDrawVert a, in ImDrawVert first, in ImDrawVert second, Vector4 clip, PreviewImage texture)
    {
        var area = Edge(a.Pos, first.Pos, second.Pos);
        if (area == 0f) return;
        var (b, c) = area > 0f ? (first, second) : (second, first);
        area = MathF.Abs(area);
        var left = Math.Max(0, (int)MathF.Floor(MathF.Max(clip.X, MathF.Min(a.Pos.X, MathF.Min(b.Pos.X, c.Pos.X)))));
        var top = Math.Max(0, (int)MathF.Floor(MathF.Max(clip.Y, MathF.Min(a.Pos.Y, MathF.Min(b.Pos.Y, c.Pos.Y)))));
        var right = Math.Min(target.Width, (int)MathF.Ceiling(MathF.Min((int)clip.Z, MathF.Max(a.Pos.X, MathF.Max(b.Pos.X, c.Pos.X)))));
        var bottom = Math.Min(target.Height, (int)MathF.Ceiling(MathF.Min((int)clip.W, MathF.Max(a.Pos.Y, MathF.Max(b.Pos.Y, c.Pos.Y)))));
        left = Math.Max(left, (int)clip.X);
        top = Math.Max(top, (int)clip.Y);
        Vector4 colorA = Color(a.Col), colorB = Color(b.Col), colorC = Color(c.Col);
        bool edgeA = IsTopLeft(b.Pos, c.Pos), edgeB = IsTopLeft(c.Pos, a.Pos), edgeC = IsTopLeft(a.Pos, b.Pos);
        var flat = a.Uv == b.Uv && b.Uv == c.Uv;
        var flatTexel = flat ? Sample(texture, a.Uv) : default;
        for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var weightA = Edge(b.Pos, c.Pos, p);
                var weightB = Edge(c.Pos, a.Pos, p);
                var weightC = Edge(a.Pos, b.Pos, p);
                if (weightA < 0f || weightB < 0f || weightC < 0f) continue;
                if ((weightA == 0f && !edgeA) || (weightB == 0f && !edgeB) || (weightC == 0f && !edgeC)) continue;
                weightA /= area;
                weightB /= area;
                weightC /= area;
                var texel = flat ? flatTexel : Sample(texture, a.Uv * weightA + b.Uv * weightB + c.Uv * weightC);
                Blend(x, y, (colorA * weightA + colorB * weightB + colorC * weightC) * texel);
            }
    }

    private static Vector4 Sample(PreviewImage texture, Vector2 uv)
    {
        var x = Math.Clamp(uv.X * texture.Width - 0.5f, 0f, texture.Width - 1f);
        var y = Math.Clamp(uv.Y * texture.Height - 0.5f, 0f, texture.Height - 1f);
        int left = (int)x, top = (int)y;
        int right = Math.Min(left + 1, texture.Width - 1), bottom = Math.Min(top + 1, texture.Height - 1);
        return Vector4.Lerp(
            Vector4.Lerp(Texel(texture, left, top), Texel(texture, right, top), x - left),
            Vector4.Lerp(Texel(texture, left, bottom), Texel(texture, right, bottom), x - left), y - top);
    }

    private static Vector4 Texel(PreviewImage image, int x, int y)
    {
        var at = (y * image.Width + x) * 4;
        return new Vector4(image.Rgba[at], image.Rgba[at + 1], image.Rgba[at + 2], image.Rgba[at + 3]) / 255f;
    }

    private void Blend(int x, int y, Vector4 color)
    {
        if (color.W <= 0f) return;
        var at = (y * target.Width + x) * 4;
        var alpha = MathF.Min(color.W, 1f);
        for (var i = 0; i < 3; i++)
            target.Rgba[at + i] = (byte)Math.Clamp(target.Rgba[at + i] * (1f - alpha) + color[i] * 255f * alpha + 0.5f, 0f, 255f);
    }

    // Dalamud's is a dual kawase blur; three box blurs come close to it.
    private void DrawBlur(Vector4 rect, Blur blur)
    {
        int left = Math.Max(0, (int)rect.X), top = Math.Max(0, (int)rect.Y);
        int right = Math.Min(target.Width, (int)rect.Z), bottom = Math.Min(target.Height, (int)rect.W);
        int width = right - left, height = bottom - top;
        if (width <= 0 || height <= 0) return;
        var pixels = new Vector3[width * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var texel = Texel(target, left + x, top + y);
                pixels[y * width + x] = new Vector3(texel.X, texel.Y, texel.Z);
            }
        var radius = Math.Max(1, (int)(blur.Strength * 4f));
        for (var pass = 0; pass < 3; pass++)
        {
            Smear(pixels, width, height, 1, width, radius);
            Smear(pixels, height, width, width, 1, radius);
        }
        var noise = 12345u;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var color = pixels[y * width + x];
                if (blur.Luminosity.W > 0f)
                {
                    var wanted = Luminance(new Vector3(blur.Luminosity.X, blur.Luminosity.Y, blur.Luminosity.Z));
                    color = Vector3.Lerp(color, color + new Vector3(wanted - Luminance(color)), blur.Luminosity.W);
                }
                color = Vector3.Lerp(color, new Vector3(blur.Tint.X, blur.Tint.Y, blur.Tint.Z), blur.Tint.W);
                noise = noise * 1664525u + 1013904223u;
                color += new Vector3(((noise >> 24) / 255f - 0.5f) * blur.Noise * 0.12f);
                Blend(left + x, top + y, new Vector4(color, Coverage(new Vector2(x + 0.5f, y + 0.5f), width, height, blur.Rounding)));
            }
    }

    private static float Luminance(Vector3 color) => Vector3.Dot(color, new Vector3(0.299f, 0.587f, 0.114f));

    private static float Coverage(Vector2 at, int width, int height, float rounding)
    {
        var half = new Vector2(width, height) / 2f;
        var corner = Vector2.Abs(at - half) - half + new Vector2(rounding);
        var distance = Vector2.Max(corner, Vector2.Zero).Length() + MathF.Min(MathF.Max(corner.X, corner.Y), 0f) - rounding;
        return Math.Clamp(0.5f - distance, 0f, 1f);
    }

    private static void Smear(Vector3[] pixels, int length, int lines, int step, int nextLine, int radius)
    {
        var line = new Vector3[length];
        for (var l = 0; l < lines; l++)
        {
            for (var i = 0; i < length; i++) line[i] = pixels[l * nextLine + i * step];
            var sum = line[0] * (radius + 1);
            for (var i = 1; i <= radius; i++) sum += line[Math.Min(i, length - 1)];
            for (var i = 0; i < length; i++)
            {
                pixels[l * nextLine + i * step] = sum / (radius * 2 + 1);
                sum += line[Math.Min(i + radius + 1, length - 1)] - line[Math.Max(i - radius, 0)];
            }
        }
    }
}
