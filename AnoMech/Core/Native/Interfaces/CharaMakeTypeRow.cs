using System.Collections.Generic;

namespace AnoMech.Core.Native.Interfaces;

// What the character creator offers one tribe and sex.
public sealed record CharaMakeTypeRow(uint Id, byte Race, byte Tribe, byte Sex, IReadOnlyList<CharaMakeMenu> Menus);

// One of the creator's menus: Count choices for the customize byte Customize. SubMenuParam and SubMenuGraphic are the
// sheet's, whose meaning goes by Type.
public sealed record CharaMakeMenu(
    uint Customize, CharaMakeMenuType Type, byte Count, IReadOnlyList<uint> SubMenuParam, IReadOnlyList<byte> SubMenuGraphic);

public enum CharaMakeMenuType : byte
{
    List = 0,
    Icons = 1,
    Palette = 2,
    EyePalette = 3,
    Checkmarks = 4,
    Slider = 5,
}
