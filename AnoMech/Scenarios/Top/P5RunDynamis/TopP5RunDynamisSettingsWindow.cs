using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5Sigma;
using Dalamud.Bindings.ImGui;
using DeltaHelloWorldOption = AnoMech.Scenarios.Top.P5Delta.HelloWorldOption;
using SigmaHelloWorldOption = AnoMech.Scenarios.Top.P5Sigma.HelloWorldOption;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

public sealed class TopP5RunDynamisSettingsWindow
{
    private static readonly string[] PartLabels = ["Delta", "Sigma", "Omega"];

    public TopP5RunDynamisStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Delta plays the whole phase, from Omega-M's arrival through Delta, Sigma and Omega. Sigma starts with Omega-M on the off tank, and Omega with Omega-F on the main tank; neither carries the Dynamis an earlier part would have left.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        TopP5RunDynamisParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p5rundynamis"))
        {
            DrawStartFrom();
            Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);
            SettingsGrid.Section("Delta");
#if DEBUG
            DrawEyeSpawn();
            DrawSwivelCannon();
#endif
            if (solo) DrawDeltaPlayerRows();
            SettingsGrid.Section("Sigma", SigmaTooltip);
#if DEBUG
            DrawNewNorthA();
#endif
            DrawCloseFar();
            DrawTowerNorthFlip();
#if DEBUG
            DrawNewNorthB();
#endif
            DrawSpinnerRotation();
            DrawOmegaFForm();
            if (solo) DrawSigmaPlayerRows();
            SettingsGrid.Section("Omega", OmegaTooltip);
            DrawAttack("First F attack:", "1f", OmegaAttack.Legs, "Legs", OmegaAttack.Staff, "Staff",
                () => Overrides.FirstFAttack, v => Overrides.FirstFAttack = v);
            DrawAttack("First M attack:", "1m", OmegaAttack.Sword, "Sword", OmegaAttack.Shield, "Shield",
                () => Overrides.FirstMAttack, v => Overrides.FirstMAttack = v);
            DrawAttack("Second F attack:", "2f", OmegaAttack.Legs, "Legs", OmegaAttack.Staff, "Staff",
                () => Overrides.SecondFAttack, v => Overrides.SecondFAttack = v);
            DrawAttack("Second M attack:", "2m", OmegaAttack.Sword, "Sword", OmegaAttack.Shield, "Shield",
                () => Overrides.SecondMAttack, v => Overrides.SecondMAttack = v);
            DrawWaveCannon();
            DrawMonitorSide();
            DrawBeetleSpawn();
            if (solo) DrawOmegaPlayerRows();
            if (solo) DrawForceButtons();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.Tether.Clear();
            Overrides.Monitor.Clear();
            Overrides.DeltaHelloWorld.Clear();
            Overrides.BeyondDefence.Clear();
            Overrides.SigmaHelloWorld.Clear();
            Overrides.Dynamis.Clear();
            Overrides.ExtraDynamis.Clear();
            Overrides.HelloWorldOrder.Clear();
            Overrides.HelloWorldType.Clear();
        }
        if (SettingsGrid.Begin("##p5rundynamisplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p5rdseat", editingSeat);
            SettingsGrid.Section("Delta");
            DrawDeltaPlayerRows();
            SettingsGrid.Section("Sigma", SigmaTooltip);
            DrawSigmaPlayerRows();
            SettingsGrid.Section("Omega", OmegaTooltip);
            DrawOmegaPlayerRows();
            DrawForceButtons();
            SettingsGrid.ForcedRecapRow("Delta tethers set:", Overrides.Tether);
            SettingsGrid.ForcedRecapRow("Delta monitor set:", Overrides.Monitor);
            SettingsGrid.ForcedRecapRow("Delta Hello World set:", Overrides.DeltaHelloWorld);
            SettingsGrid.ForcedRecapRow("Beyond Defence set:", Overrides.BeyondDefence);
            SettingsGrid.ForcedRecapRow("Sigma Hello World set:", Overrides.SigmaHelloWorld);
            SettingsGrid.ForcedRecapRow("Sigma Dynamis set:", Overrides.Dynamis);
            SettingsGrid.ForcedRecapRow("Omega Hello World set:", Overrides.HelloWorldOrder);
            SettingsGrid.ForcedRecapRow("Extra dynamis set:", Overrides.ExtraDynamis);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private const string SigmaTooltip =
        "Its Dynamis row counts only for a run that starts at Sigma: after Delta, Dynamis is what Delta's Hello World left.";

    private const string OmegaTooltip =
        "Its extra dynamis row counts only for a run that starts at Omega: after Sigma, Dynamis is what Sigma's Hello World left.";

    private void ResetFight()
    {
        Overrides.EyeSpawn = null;
        Overrides.SwivelCannonSide = null;
        Overrides.NewNorthA = null;
        Overrides.NewNorthB = null;
        Overrides.CloseFarTether = null;
        Overrides.TowerNorthFlip = null;
        Overrides.SpinnerRotation = null;
        Overrides.OmegaFForm = null;
        Overrides.FirstFAttack = null;
        Overrides.FirstMAttack = null;
        Overrides.SecondFAttack = null;
        Overrides.SecondMAttack = null;
        Overrides.FirstWaveCannonFront = null;
        Overrides.MonitorSide = null;
        Overrides.BettleSpawnDirection = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Tether.Mine = null;
        Overrides.Monitor.Mine = null;
        Overrides.DeltaHelloWorld.Mine = null;
        Overrides.BeyondDefence.Mine = null;
        Overrides.SigmaHelloWorld.Mine = null;
        Overrides.Dynamis.Mine = null;
        Overrides.ExtraDynamis.Mine = null;
        Overrides.HelloWorldOrder.Mine = null;
        Overrides.HelloWorldType.Mine = null;
    }

    private void DrawStartFrom()
        => Overrides.StartFrom = StartFromSetting.Row("##p5rdstart", Overrides.StartFrom, TopP5RunDynamisParts.All, PartLabels, StartFromTip);

    private void DrawDeltaPlayerRows()
    {
        DrawTetherAssignment();

        var tether = Overrides.Tether.Effective(editingSeat);
        var closeOnly = tether is
            PlayerTetherAssignment.FarAny or
            PlayerTetherAssignment.FarInner or
            PlayerTetherAssignment.FarOuter;
        var bdOnly = closeOnly || tether == PlayerTetherAssignment.CloseOuter;

        if (closeOnly) ImGui.BeginDisabled();
        DrawMonitor();
        DrawDeltaHelloWorld();
        if (closeOnly) ImGui.EndDisabled();

        if (bdOnly) ImGui.BeginDisabled();
        DrawBeyondDefence();
        if (bdOnly) ImGui.EndDisabled();
    }

    private void DrawSigmaPlayerRows()
    {
        DrawSigmaHelloWorld();
        DrawDynamis();
    }

    private void DrawOmegaPlayerRows()
    {
        DrawExtraDynamis();
        DrawHelloWorldOrder();
        DrawHelloWorldType();
    }

#if DEBUG
    private void DrawEyeSpawn()
    {
        var v = Overrides.EyeSpawn;
        SettingsGrid.Row("Eye spawn:");
        if (SettingsGrid.Option("Auto##p5rdeye", v == null)) Overrides.EyeSpawn = null;
        foreach (var (name, eye) in new[] { ("North", NorthSouth.North), ("East", NorthSouth.East), ("South", NorthSouth.South), ("West", NorthSouth.West) })
        {
            if (SettingsGrid.Option($"{name}##p5rdeye", v == eye)) Overrides.EyeSpawn = eye;
        }
    }

    private void DrawSwivelCannon()
    {
        var v = Overrides.SwivelCannonSide;
        SettingsGrid.Row("Swivel Cannon:");
        if (SettingsGrid.Option("Auto##p5rdswivel", v == null)) Overrides.SwivelCannonSide = null;
        if (SettingsGrid.Option("Left##p5rdswivel", v == Side.Left)) Overrides.SwivelCannonSide = Side.Left;
        if (SettingsGrid.Option("Right##p5rdswivel", v == Side.Right)) Overrides.SwivelCannonSide = Side.Right;
    }

    private void DrawNewNorthA()
    {
        SettingsGrid.Row("New north (A — sigma resolve):");
        if (SettingsGrid.Option("Auto##p5rdnorthA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##p5rdnorthA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }

    private void DrawNewNorthB()
    {
        SettingsGrid.Row("New north (B — second half):");
        if (SettingsGrid.Option("Auto##p5rdnorthB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##p5rdnorthB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawTetherAssignment()
    {
        var t = Overrides.Tether.Effective(editingSeat);
        SettingsGrid.PlayerRow("tether:");
        if (SettingsGrid.Option("Auto##p5rdtether", t == null)) SetTether(null);
        if (SettingsGrid.Option("Close any##p5rdtether", t == PlayerTetherAssignment.CloseAny)) SetTether(PlayerTetherAssignment.CloseAny);
        if (SettingsGrid.Option("Close inner##p5rdtether", t == PlayerTetherAssignment.CloseInner)) SetTether(PlayerTetherAssignment.CloseInner);
        if (SettingsGrid.Option("Close outer##p5rdtether", t == PlayerTetherAssignment.CloseOuter)) SetTether(PlayerTetherAssignment.CloseOuter);
        if (SettingsGrid.Option("Far any##p5rdtether", t == PlayerTetherAssignment.FarAny)) SetTether(PlayerTetherAssignment.FarAny);
        if (SettingsGrid.Option("Far inner##p5rdtether", t == PlayerTetherAssignment.FarInner)) SetTether(PlayerTetherAssignment.FarInner);
        if (SettingsGrid.Option("Far outer##p5rdtether", t == PlayerTetherAssignment.FarOuter)) SetTether(PlayerTetherAssignment.FarOuter);
    }

    private void SetTether(PlayerTetherAssignment? value) => Overrides.Tether.Set(editingSeat, value);

    private void DrawMonitor()
    {
        var m = Overrides.Monitor.Effective(editingSeat);
        SettingsGrid.PlayerRow("monitor:");
        if (SettingsGrid.Option("Auto##p5rdmon", m == null)) Overrides.Monitor.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##p5rdmon", m == true)) Overrides.Monitor.Set(editingSeat, true);
        if (SettingsGrid.Option("No##p5rdmon", m == false)) Overrides.Monitor.Set(editingSeat, false);
    }

    private void DrawDeltaHelloWorld()
    {
        var h = Overrides.DeltaHelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (SettingsGrid.Option("Auto##p5rddhw", h == null)) Overrides.DeltaHelloWorld.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##p5rddhw", h == DeltaHelloWorldOption.Near)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.Near);
        if (SettingsGrid.Option("Far##p5rddhw", h == DeltaHelloWorldOption.Far)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.Far);
        if (SettingsGrid.Option("No##p5rddhw", h == DeltaHelloWorldOption.No)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.No);
    }

    private void DrawBeyondDefence()
    {
        var b = Overrides.BeyondDefence.Effective(editingSeat);
        SettingsGrid.PlayerRow("Beyond Defence:");
        if (SettingsGrid.Option("Auto##p5rdbd", b == null)) Overrides.BeyondDefence.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##p5rdbd", b == true)) Overrides.BeyondDefence.Set(editingSeat, true);
        if (SettingsGrid.Option("No##p5rdbd", b == false)) Overrides.BeyondDefence.Set(editingSeat, false);
    }

    private void DrawCloseFar()
    {
        var v = Overrides.CloseFarTether;
        SettingsGrid.Row("Tether range:");
        if (SettingsGrid.Option("Auto##p5rdcf", v == null)) Overrides.CloseFarTether = null;
        if (SettingsGrid.Option("Mid##p5rdcf", v == TopP5SigmaGlitch.Mid)) Overrides.CloseFarTether = TopP5SigmaGlitch.Mid;
        if (SettingsGrid.Option("Far##p5rdcf", v == TopP5SigmaGlitch.Far)) Overrides.CloseFarTether = TopP5SigmaGlitch.Far;
    }

    private void DrawTowerNorthFlip()
    {
        var v = Overrides.TowerNorthFlip;
        SettingsGrid.Row("Tower-north flip:");
        if (SettingsGrid.Option("Auto##p5rdflip", v == null)) Overrides.TowerNorthFlip = null;
        if (SettingsGrid.Option("Yes##p5rdflip", v == true)) Overrides.TowerNorthFlip = true;
        if (SettingsGrid.Option("No##p5rdflip", v == false)) Overrides.TowerNorthFlip = false;
    }

    private void DrawSpinnerRotation()
    {
        var v = Overrides.SpinnerRotation;
        SettingsGrid.Row("Spinner rotation:");
        if (SettingsGrid.Option("Auto##p5rdspin", v == null)) Overrides.SpinnerRotation = null;
        if (SettingsGrid.Option("CW##p5rdspin", v == Rotation.Clockwise)) Overrides.SpinnerRotation = Rotation.Clockwise;
        if (SettingsGrid.Option("CCW##p5rdspin", v == Rotation.CounterClockwise)) Overrides.SpinnerRotation = Rotation.CounterClockwise;
    }

    private void DrawOmegaFForm()
    {
        var v = Overrides.OmegaFForm;
        SettingsGrid.Row("Omega-F form:");
        if (SettingsGrid.Option("Auto##p5rdform", v == null)) Overrides.OmegaFForm = null;
        if (SettingsGrid.Option("Leg blades##p5rdform", v == OmegaAttack.Legs)) Overrides.OmegaFForm = OmegaAttack.Legs;
        if (SettingsGrid.Option("Staff##p5rdform", v == OmegaAttack.Staff)) Overrides.OmegaFForm = OmegaAttack.Staff;
    }

    private void DrawSigmaHelloWorld()
    {
        var h = Overrides.SigmaHelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (SettingsGrid.Option("Auto##p5rdshw", h == null)) Overrides.SigmaHelloWorld.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##p5rdshw", h == SigmaHelloWorldOption.Near)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.Near);
        if (SettingsGrid.Option("Far##p5rdshw", h == SigmaHelloWorldOption.Far)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.Far);
        if (SettingsGrid.Option("None##p5rdshw", h == SigmaHelloWorldOption.No)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.No);
    }

    private void DrawDynamis()
    {
        var d = Overrides.Dynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("Dynamis at the start:");
        if (SettingsGrid.Option("Auto##p5rddyn", d == null)) Overrides.Dynamis.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##p5rddyn", d == true)) Overrides.Dynamis.Set(editingSeat, true);
        if (SettingsGrid.Option("No##p5rddyn", d == false)) Overrides.Dynamis.Set(editingSeat, false);
    }

    private static void DrawAttack(string label, string suffix,
                                   OmegaAttack optionA, string nameA,
                                   OmegaAttack optionB, string nameB,
                                   Func<OmegaAttack?> get, Action<OmegaAttack?> set)
    {
        var v = get();
        SettingsGrid.Row(label);
        if (SettingsGrid.Option($"Auto##p5rd{suffix}", v == null)) set(null);
        if (SettingsGrid.Option($"{nameA}##p5rd{suffix}", v == optionA)) set(optionA);
        if (SettingsGrid.Option($"{nameB}##p5rd{suffix}", v == optionB)) set(optionB);
    }

    private void DrawWaveCannon()
    {
        var v = Overrides.FirstWaveCannonFront;
        SettingsGrid.Row("Diffuse Wave Cannon:");
        if (SettingsGrid.Option("Auto##p5rdwc", v == null)) Overrides.FirstWaveCannonFront = null;
        if (SettingsGrid.Option("Horizontal##p5rdwc", v == false)) Overrides.FirstWaveCannonFront = false;
        if (SettingsGrid.Option("Vertical##p5rdwc", v == true)) Overrides.FirstWaveCannonFront = true;
    }

    private void DrawMonitorSide()
    {
        var v = Overrides.MonitorSide;
        SettingsGrid.Row("Monitor side:");
        if (SettingsGrid.Option("Auto##p5rdomon", v == null)) Overrides.MonitorSide = null;
        if (SettingsGrid.Option("Left##p5rdomon", v == MonitorSide.Left)) Overrides.MonitorSide = MonitorSide.Left;
        if (SettingsGrid.Option("Right##p5rdomon", v == MonitorSide.Right)) Overrides.MonitorSide = MonitorSide.Right;
    }

    private void DrawBeetleSpawn()
    {
        SettingsGrid.Row("Beetle spawn:");
        if (SettingsGrid.Option("Auto##p5rdbeetle", Overrides.BettleSpawnDirection == null)) Overrides.BettleSpawnDirection = null;
        foreach (var d in Direction.Cardinal)
        {
            if (SettingsGrid.Option($"{d.Name()}##p5rdbeetle", Overrides.BettleSpawnDirection == d)) Overrides.BettleSpawnDirection = d;
        }
    }

    private void DrawExtraDynamis()
    {
        var v = Overrides.ExtraDynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("extra dynamis stack:");
        if (SettingsGrid.Option("Auto##p5rdxdyn", v == null)) Overrides.ExtraDynamis.Set(editingSeat, null);
        if (SettingsGrid.Option("No##p5rdxdyn", v == false)) Overrides.ExtraDynamis.Set(editingSeat, false);
        if (SettingsGrid.Option("Yes##p5rdxdyn", v == true)) Overrides.ExtraDynamis.Set(editingSeat, true);
    }

    private void DrawHelloWorldOrder()
    {
        var v = Overrides.HelloWorldOrder.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World order:");
        if (SettingsGrid.Option("Auto##p5rdhwo", v == null)) SetOrder(null);
        if (SettingsGrid.Option("Any##p5rdhwo", v == HelloWorldOrderOption.Any)) SetOrder(HelloWorldOrderOption.Any);
        if (SettingsGrid.Option("First##p5rdhwo", v == HelloWorldOrderOption.First)) SetOrder(HelloWorldOrderOption.First);
        if (SettingsGrid.Option("Second##p5rdhwo", v == HelloWorldOrderOption.Second)) SetOrder(HelloWorldOrderOption.Second);
        if (SettingsGrid.Option("None##p5rdhwo", v == HelloWorldOrderOption.None)) SetOrder(HelloWorldOrderOption.None);
    }

    private void DrawHelloWorldType()
    {
        var v = Overrides.HelloWorldType.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World type:");
        if (SettingsGrid.Option("Auto##p5rdhwt", v == null)) Overrides.HelloWorldType.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##p5rdhwt", v == HelloWorldTypeOption.Near)) Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Near);
        if (SettingsGrid.Option("Far##p5rdhwt", v == HelloWorldTypeOption.Far)) Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Far);
    }

    private void SetOrder(HelloWorldOrderOption? option) => Overrides.HelloWorldOrder.Set(editingSeat, option);

    private void DrawForceButtons()
    {
        var who = PerRole.SeatsActive ? $" ({SettingsGrid.RoleLabel(editingSeat)})" : "";
        SettingsGrid.Row($"Force take{who}");
        if (SettingsGrid.Button("Monitor"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.Second);
        }
        if (SettingsGrid.Button("Tether"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.First);
        }
    }
}
