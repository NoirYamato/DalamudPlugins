using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Statice;

public sealed class AaiStaticeSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "First dartboard", "Surprise Balloon", "Present Box", "Second dartboard", "Second Present Box"];
    private static readonly string[] TrapLabels = ["Stack", "Spread"];
    private static readonly string[] SliceLabels = ["Auto", "1", "2", "3", "4", "5", "6"];
    private static readonly string[] MarchLabels = ["Forward", "Back", "Left", "Right"];
    private static readonly string[] DartLabels = ["Yes", "No"];

    private static readonly AaiTrap[] Traps = Enum.GetValues<AaiTrap>();
    private static readonly AaiMarch[] Marches = Enum.GetValues<AaiMarch>();
    private static readonly AaiDart[] Darts = Enum.GetValues<AaiDart>();

    public AaiStaticeStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts her in the middle just before that mechanic.";
    private const string TrapTip = "Which Trapshooting comes first. She misloads her first round for a stack and her last one for a spread.";
    private const string SliceTip = "Trigger Happy: the slice left blank, one below the number of the other round she misloads.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AaiStaticeParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##aaistatice"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##aaistastart", Overrides.StartFrom, AaiStaticeParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.FirstGunFirst = SettingsGrid.Radios("First trap:", "##aaistatrap1", Overrides.FirstGunFirst, Traps, TrapLabels, TrapTip);
            Overrides.FirstGunBlank = SettingsGrid.Combo("First safe slice:", "##aaistaslice1", Overrides.FirstGunBlank, SliceLabels, SliceTip);
            Overrides.SecondGunFirst = SettingsGrid.Radios("Trap at the dartboard:", "##aaistatrap2", Overrides.SecondGunFirst, Traps, TrapLabels,
                "First dartboard: which Trapshooting comes with it. The other one comes with the balloons' march.");
            Overrides.SecondGunBlank = SettingsGrid.Combo("Second safe slice:", "##aaistaslice2", Overrides.SecondGunBlank, SliceLabels, SliceTip);
            Overrides.FirstPop = SettingsGrid.Radios("First balloon:", "##aaistapop", Overrides.FirstPop, Enum.GetValues<AaiPop>(), ["West", "East"],
                "Surprise Balloon: the one that bursts first.");
            Overrides.Presents = SettingsGrid.Radios("Bombs at the presents:", "##aaistapattern", Overrides.Presents, Enum.GetValues<AaiPattern>(),
                ["Side by side", "Apart"], "First Present Box: how the two outer bombs that go off stand.");
            Overrides.Forbidden = SettingsGrid.Radios("Forbidden colour:", "##aaistacolour", Overrides.Forbidden, Enum.GetValues<AaiColour>(),
                ["Yellow", "Blue", "Red"], "Second dartboard: the colour the homing pattern is on.");
            Overrides.ArmsTurn = SettingsGrid.Radios("Fire arms:", "##aaistaturn", Overrides.ArmsTurn, Enum.GetValues<AaiTurn>(),
                ["Clockwise", "Counter-clockwise"], "Second dartboard: the way they turn.");
            Overrides.LastGunFirst = SettingsGrid.Radios("Last trap order:", "##aaistatrap3", Overrides.LastGunFirst, Traps, TrapLabels, TrapTip);
            Overrides.LastGunBlank = SettingsGrid.Combo("Last safe slice:", "##aaistaslice3", Overrides.LastGunBlank, SliceLabels, SliceTip);
            Overrides.ShortMarch = SettingsGrid.Radios("40s march:", "##aaistashort", Overrides.ShortMarch, Marches, MarchLabels,
                "Second Present Box: the way both players with the short timer march.");
            Overrides.LongMarch = SettingsGrid.Radios("51s march:", "##aaistalong", Overrides.LongMarch, Marches, MarchLabels,
                "Second Present Box: the way both players with the long timer march.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first dart:", "##aaistadart1", Overrides.FirstDarts, PartyRole.MainTank, Darts, DartLabels,
                "First dartboard: whether you hold one of the three darts.");
            SettingsGrid.PlayerRadios("first march:", "##aaistamarch", Overrides.FirstMarch, PartyRole.MainTank, Marches, MarchLabels,
                "Surprise Balloon: the way you march after it.");
            SettingsGrid.PlayerRadios("present:", "##aaistachaser", Overrides.Chasers, PartyRole.MainTank, Enum.GetValues<AaiChaser>(), ["Missile", "Claw"],
                "First Present Box: what comes after you. The two with a missile are chained.");
            SettingsGrid.PlayerRadios("second dart:", "##aaistadart2", Overrides.LastDarts, PartyRole.MainTank, Darts, DartLabels,
                "Second dartboard: whether you hold one of the two darts.");
            SettingsGrid.PlayerRadios("second fireworks:", "##aaistafirework", Overrides.LastFireworks, PartyRole.MainTank, Enum.GetValues<AaiFirework>(), ["Chain", "Stack"],
                "Second dartboard: chained, or one of the two who stack.");
            SettingsGrid.PlayerRadios("last timer:", "##aaistatimer", Overrides.LastTimers, PartyRole.MainTank, Enum.GetValues<AaiTimer>(), ["40s", "51s"],
                "Second Present Box: when you march.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FirstGunFirst = Overrides.SecondGunFirst = Overrides.LastGunFirst = null;
        Overrides.FirstGunBlank = Overrides.SecondGunBlank = Overrides.LastGunBlank = null;
        Overrides.FirstPop = null;
        Overrides.Presents = null;
        Overrides.Forbidden = null;
        Overrides.ArmsTurn = null;
        Overrides.ShortMarch = Overrides.LongMarch = null;
        Overrides.FirstDarts.Mine = Overrides.LastDarts.Mine = null;
        Overrides.FirstMarch.Mine = null;
        Overrides.Chasers.Mine = null;
        Overrides.LastFireworks.Mine = null;
        Overrides.LastTimers.Mine = null;
    }
}
