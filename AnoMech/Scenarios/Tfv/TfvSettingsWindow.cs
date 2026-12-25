using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tfv;

public sealed class TfvSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "First chains", "Shackles and Hellish Earth", "Crime and Punishment", "Bounds with chains", "Fevered Flame", "Second towers"];

    private static readonly TfvWall[] Walls = Enum.GetValues<TfvWall>();
    private static readonly TfvWallArrows[] Arrows = Enum.GetValues<TfvWallArrows>();
    private static readonly TfvGriefsPart[] Adds = Enum.GetValues<TfvGriefsPart>();
    private static readonly TfvRing[] Rings = Enum.GetValues<TfvRing>();
    private static readonly TfvSide[] Sides = Enum.GetValues<TfvSide>();
    private static readonly TfvBoss[] Bosses = Enum.GetValues<TfvBoss>();
    private static readonly PartyRole[] Damage = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];
    private static readonly PartyRole[] Everyone = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    public TfvStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts everyone where that part begins, with a full minute of Vengeance.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, TfvParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##tfv"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##tfvstart", Overrides.StartFrom, TfvParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Strat");
            FlamePlanRow();
            ChainSpotsRow();
            SettingsGrid.Section("Rolls");
            Overrides.FirstSafeWall = SettingsGrid.Radios("Blaze 1 safe:", "##tfvblaze1", Overrides.FirstSafeWall, Walls, ["North", "South"],
                "The wall Scourging Blaze leaves a safe spot at. The second one always leaves the other wall.");
            Overrides.ThirdSafeWall = SettingsGrid.Radios("Blaze 3 safe:", "##tfvblaze3", Overrides.ThirdSafeWall, Walls, ["North", "South"],
                "The same for the third Scourging Blaze. The fourth one always leaves the other wall.");
            Overrides.FirstBounds = BoundsRow("Bounds 1:", "##tfvbounds1", Overrides.FirstBounds);
            Overrides.SecondBounds = BoundsRow("Bounds 2:", "##tfvbounds2", Overrides.SecondBounds);
            Overrides.FourthBounds = BoundsRow("Bounds 4:", "##tfvbounds4", Overrides.FourthBounds);
            Overrides.FifthBounds = BoundsRow("Bounds 5:", "##tfvbounds5", Overrides.FifthBounds);
            Overrides.FirstBlade = BladeRow(0, Overrides.FirstBlade);
            Overrides.SecondBlade = BladeRow(1, Overrides.SecondBlade);
            Overrides.ThirdBlade = BladeRow(2, Overrides.ThirdBlade);
            Overrides.FourthBlade = BladeRow(3, Overrides.FourthBlade);
            Overrides.FirstAdds = SettingsGrid.Radios("With Blade 1:", "##tfvadds1", Overrides.FirstAdds, Adds, ["Fire", "Chains"],
                "What Eminent Grief casts with the first Blade of First Light. With the second one he always casts the other.");
            Overrides.ThirdAdds = SettingsGrid.Radios("With Blade 3:", "##tfvadds3", Overrides.ThirdAdds, Adds, ["Fire", "Chains"],
                "What Eminent Grief casts with the third Blade of First Light. With the fourth one he always casts the other.");
            Overrides.FirstTail = TailRow("Tail 1:", "##tfvtail1", Overrides.FirstTail);
            Overrides.SecondTail = TailRow("Tail 2:", "##tfvtail2", Overrides.SecondTail);
            Overrides.ThirdTail = TailRow("Tail 3:", "##tfvtail3", Overrides.ThirdTail);
            Overrides.FirstDrain = DrainRow("Drain 1:", "##tfvdrain1", Overrides.FirstDrain);
            Overrides.SecondDrain = DrainRow("Drain 2:", "##tfvdrain2", Overrides.SecondDrain);
            SettingsGrid.Section("Who gets what");
            Overrides.FirstRings = RingRow("Rings 1:", "##tfvrings1", Overrides.FirstRings);
            Overrides.SecondRings = RingRow("Rings 2:", "##tfvrings2", Overrides.SecondRings);
            Overrides.ThirdRings = RingRow("Rings 3:", "##tfvrings3", Overrides.ThirdRings);
            Overrides.FourthRings = RingRow("Rings 4:", "##tfvrings4", Overrides.FourthRings);
            Overrides.FirstChains = SeatRow("Tank's chain 1:", "##tfvchains1", Overrides.FirstChains, Damage, "Whom Searing Chains tie the tank to; the healer gets the other.");
            Overrides.SecondChains = SeatRow("Tank's chain 2:", "##tfvchains2", Overrides.SecondChains, Damage, "Whom Searing Chains tie the tank to; the healer gets the other.");
            Overrides.ThirdChains = SeatRow("Tank's chain 3:", "##tfvchains3", Overrides.ThirdChains, Damage, "Whom Searing Chains tie the tank to; the healer gets the other.");
            Overrides.FirstSpinelash = SeatRow("Spinelash 1:", "##tfvspine1", Overrides.FirstSpinelash, Everyone, "Whom Spinelash marks.");
            Overrides.SecondSpinelash = SeatRow("Spinelash 2:", "##tfvspine2", Overrides.SecondSpinelash, Everyone, "Whom Spinelash marks.");
            Overrides.ThirdSpinelash = SeatRow("Spinelash 3:", "##tfvspine3", Overrides.ThirdSpinelash, Everyone, "Whom Spinelash marks.");
            Overrides.FirstSinBearer = SeatRow("Sin Bearer:", "##tfvsin", Overrides.FirstSinBearer, Everyone, "Who bears Crime and Punishment first.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void FlamePlanRow()
    {
        SettingsGrid.Row("Fevered Flame:");
        SettingsGrid.Tip("How many Flameborn the party lets fuse. One merge is what most European parties do.");
        if (SettingsGrid.Option("One merge##tfvflame", Overrides.FlamePlan is null or TfvFlamePlan.OneMerge)) Overrides.FlamePlan = null;
        if (SettingsGrid.Option("Two merges##tfvflame", Overrides.FlamePlan == TfvFlamePlan.TwoMerges)) Overrides.FlamePlan = TfvFlamePlan.TwoMerges;
        if (SettingsGrid.Option("Triple merge##tfvflame", Overrides.FlamePlan == TfvFlamePlan.TripleMerge)) Overrides.FlamePlan = TfvFlamePlan.TripleMerge;
    }

    private void ChainSpotsRow()
    {
        SettingsGrid.Row("Searing Chains:");
        SettingsGrid.Tip("Where the bots run to break the chains. Each has a waymark set of its own.");
        if (SettingsGrid.Option("Uptime spots##tfvspots", Overrides.ChainSpots is null or TfvChainSpots.Uptime)) Overrides.ChainSpots = null;
        if (SettingsGrid.Option("Safety spots##tfvspots", Overrides.ChainSpots == TfvChainSpots.Safety)) Overrides.ChainSpots = TfvChainSpots.Safety;
    }

    private static TfvWallArrows? BoundsRow(string label, string id, TfvWallArrows? pick) =>
        SettingsGrid.Radios(label, id, pick, Arrows, ["Get out", "Stay in"], "Whether the walls of Bounds of Sin point inward or outward. The third time is always get out.");

    private static TfvBlade? BladeRow(int time, TfvBlade? pick)
    {
        var blades = TfvState.BladesAt(time);
        return SettingsGrid.Radios($"Blade {time + 1}:", $"##tfvblade{time + 1}", pick, [.. blades], [.. blades.Select(BladeLabel)],
            "Where Blade of First Light hits, and whether it is the shorter or the longer bar.");
    }

    private static string BladeLabel(TfvBlade blade) => blade switch
    {
        TfvBlade.MiddleFirst => "Middle first",
        TfvBlade.SidesFirst => "Sides first",
        TfvBlade.MiddleSecond => "Middle second",
        _ => "Sides second",
    };

    private static TfvSide? TailRow(string label, string id, TfvSide? pick) =>
        SettingsGrid.Radios(label, id, pick, Sides, ["West", "East"], "The side the tail sweeps to after Manifold Lashings.");

    private static TfvBoss? DrainRow(string label, string id, TfvBoss? pick) =>
        SettingsGrid.Radios(label, id, pick, Bosses, ["Grief first", "Eater first"], "Whose Drain Aether goes off first. Grief's spares Light Vengeance, the Eater's Dark.");

    private static TfvRing? RingRow(string label, string id, TfvRing? pick) =>
        SettingsGrid.Radios(label, id, pick, Rings, ["Tank and healer light", "Tank and healer dark"], "The colour of the tank's ring and the healer's; the other two get the other.");

    private static PartyRole? SeatRow(string label, string id, PartyRole? pick, PartyRole[] seats, string tip) =>
        SettingsGrid.Radios(label, id, pick, seats, SeatLabels(seats), tip);

    private static string[] SeatLabels(PartyRole[] seats) => Array.ConvertAll(seats, seat => SettingsGrid.RoleLabel(seat, PartySeats.Light));

    private void Reset()
    {
        Overrides.FlamePlan = null;
        Overrides.ChainSpots = null;
        Overrides.FirstSafeWall = Overrides.ThirdSafeWall = null;
        Overrides.FirstBounds = Overrides.SecondBounds = Overrides.FourthBounds = Overrides.FifthBounds = null;
        Overrides.FirstBlade = Overrides.SecondBlade = Overrides.ThirdBlade = Overrides.FourthBlade = null;
        Overrides.FirstAdds = Overrides.ThirdAdds = null;
        Overrides.FirstRings = Overrides.SecondRings = Overrides.ThirdRings = Overrides.FourthRings = null;
        Overrides.FirstChains = Overrides.SecondChains = Overrides.ThirdChains = null;
        Overrides.FirstSpinelash = Overrides.SecondSpinelash = Overrides.ThirdSpinelash = null;
        Overrides.FirstTail = Overrides.SecondTail = Overrides.ThirdTail = null;
        Overrides.FirstSinBearer = null;
        Overrides.FirstDrain = Overrides.SecondDrain = null;
    }
}
