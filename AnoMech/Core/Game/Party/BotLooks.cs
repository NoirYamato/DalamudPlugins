using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;

namespace AnoMech.Core.Game.Party;

// The bodies of the party's doppels, as customize bytes: no two of one race, and each drawn from what the character
// creator offers its race, tribe and sex. The gear stays the preset's, so a seat's job still reads at a glance.
public static class BotLooks
{
    private const int CustomizeLength = 26;
    private const int Races = 8;
    private const byte Adult = 1;
    private const byte HighlightsOn = 0x80;

    // One in this many, of a face's features and of the heads with highlights.
    private const int FeatureOdds = 5;
    private const int HighlightsOdds = 3;

    // The customize bytes a body can't be read off the menus for.
    private const int Race = 0;
    private const int Sex = 1;
    private const int BodyType = 2;
    private const int Tribe = 4;
    private const int Hairstyle = 6;
    private const int Highlights = 7;
    private const int HairColor = 10;
    private const int HighlightsColor = 11;
    private const int LeftEyeColor = 15;
    private const int FacePaint = 24;

    // The seed of a party no other client sees. A test's own under FakeGame.
    internal static Func<int> NextSeed { get; set; } = () => Random.Shared.Next();

    // Indexed by PartyRole. Null for a body the creator's sheet can't make: a look is never what keeps a party from its seats.
    public static IReadOnlyList<byte[]?> Deal(int seed)
    {
        var rng = new Rng(seed);
        return rng.Shuffle(Enumerable.Range(1, Races)).Select(race =>
        {
            try
            {
                return Body(race, rng);
            }
            catch (Exception e)
            {
                DiagnosticLog.Warn($"[BotLooks] no body of race {race} for seed {seed}: {e.GetType().Name}: {e.Message}");
                return null;
            }
        }).ToList();
    }

    private static byte[]? Body(int race, Rng rng)
    {
        var tribe = race * 2 - rng.Next(2);
        if (Natives.Data.CharaMakeType((uint)((tribe - 1) * 2 + rng.Next(2))) is not { } creator) return null;

        var look = new byte[CustomizeLength];
        look[Race] = creator.Race;
        look[Sex] = creator.Sex;
        look[BodyType] = Adult;
        look[Tribe] = creator.Tribe;
        var feature = 0;
        foreach (var menu in creator.Menus)
        {
            switch (menu.Type)
            {
                case CharaMakeMenuType.List or CharaMakeMenuType.Icons when SetsItsByte(menu):
                    look[menu.Customize] = Choice(menu, rng.Next(menu.Count));
                    break;
                case CharaMakeMenuType.Palette:
                    look[menu.Customize] = (byte)rng.Next(menu.Count);
                    break;
                case CharaMakeMenuType.EyePalette:
                    look[menu.Customize] = look[LeftEyeColor] = (byte)rng.Next(menu.Count);
                    break;
                case CharaMakeMenuType.Checkmarks:
                    for (var i = 0; i < menu.Count; i++, feature++)
                        if (rng.Next(FeatureOdds) == 0) look[menu.Customize] |= (byte)(1 << feature);
                    break;
                case CharaMakeMenuType.Slider:
                    look[menu.Customize] = (byte)rng.Next(menu.Count + 1);
                    break;
            }
        }
        look[HighlightsColor] = look[HairColor];
        if (rng.Next(HighlightsOdds) == 0)
        {
            look[Highlights] = HighlightsOn;
            look[HighlightsColor] = (byte)rng.Next(creator.Menus.First(menu => menu.Customize == HairColor).Count);
        }
        return look;
    }

    // The voice is listed under byte 0 and the size of the irises under the left eye's colour, and neither goes there.
    // Face paint is left off.
    private static bool SetsItsByte(CharaMakeMenu menu) => menu.Customize is not (Race or LeftEyeColor or FacePaint);

    // A hairstyle's choices are rows of a sheet of their own.
    private static byte Choice(CharaMakeMenu menu, int choice)
        => menu.Customize == Hairstyle
            ? Natives.Data.CharaMakeFeature(menu.SubMenuParam[choice]) ?? 1
            : menu.SubMenuGraphic[choice];
}
