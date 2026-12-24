using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace AnoMech.Look;

// The banner the Duty Finder shows for a duty; null until it has loaded, or for a duty without one.
internal static class DutyArt
{
    private const uint DancingMad = 1363;

    private static readonly Dictionary<uint, uint> Images = [];

    // What a thumbnail is cut round: the middle, but for the banner whose middle is dark.
    public static Vector2 Focus(uint territoryId) => territoryId == DancingMad ? new Vector2(0.69f, 0.35f) : new Vector2(0.5f, 0.45f);

    public static IDalamudTextureWrap? Of(uint territoryId)
    {
        if (!Images.TryGetValue(territoryId, out var image)) Images[territoryId] = image = Natives.Data.DutyImage(territoryId) ?? 0;
        return image == 0 ? null : Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(image)).GetWrapOrDefault();
    }
}
