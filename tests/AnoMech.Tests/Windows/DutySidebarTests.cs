using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Windows;

namespace AnoMech.Tests;

// What the main window's sidebar shows for each duty.
public sealed class DutySidebarTests
{
    private static readonly IReadOnlyList<Duty> Duties = ScenarioCatalog.Create().Duties;

    [Test]
    public void EveryDutyGoesByTheNamePlayersCallIt()
        => Assert.That(Duties.ToDictionary(duty => duty.Name, MainWindow.ShortName), Is.SupersetOf(new Dictionary<string, string>
        {
            ["Dancing Mad"] = "DMU",
            ["Futures Rewritten"] = "FRU",
            ["The Omega Protocol"] = "TOP",
            ["Dragonsong's Reprise"] = "DSR",
            ["The Epic of Alexander"] = "TEA",
            ["The Weapon's Refrain"] = "UWU",
            ["The Unending Coil of Bahamut"] = "UCoB",
            ["Another Sil'dihn Subterrane"] = "ASS",
            ["Another Mount Rokkon"] = "AMR",
            ["Another Aloalo Island"] = "AAI",
            ["Another Merchant's Tale"] = "AMT",
            ["The Final Verse (Quantum)"] = "TFV",
        }));

    [Test]
    public void NoTwoDutiesShareAShortName() => Assert.That(Duties.Select(MainWindow.ShortName), Is.Unique);

    [Test]
    public void EveryDutyHasABanner()
    {
        FakeGame.Install();
        Assert.That(Duties.SelectMany(duty => duty.Rooms).Where(room => Natives.Data.DutyImage(room.TerritoryId) is null).Select(room => room.PlaceName()), Is.Empty);
    }
}
