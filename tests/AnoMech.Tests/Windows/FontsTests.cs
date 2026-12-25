using AnoMech.Look;

namespace AnoMech.Tests;

// The windows' own font holds Latin and signs only; a text with anything else is drawn in Dalamud's.
public class FontsTests
{
    [TestCase("Akh Morn · 2.5 s — “Élan” → ≥ 3 yalms…", true)]
    [TestCase("", true)]
    [TestCase("ends with \u017F and \u22FF", true)]
    [TestCase("Healer died: アク・モーン", false)]
    [TestCase("龍炎", false)]
    public void HasLatinAndSignsOnly(string text, bool has) => Assert.That(Fonts.Has(text), Is.EqualTo(has));
}
