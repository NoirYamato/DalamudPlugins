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

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        TopP5RunDynamisParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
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
            SettingsGrid.End();
        }
        if (solo) DrawForceButtons();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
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
        DrawForceButtons();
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
        => Overrides.StartFrom = StartFromSetting.Row("##p5rdstart", Overrides.StartFrom, TopP5RunDynamisParts.All, PartLabels,
            "Delta plays the whole phase, from Omega-M's arrival through Delta, Sigma and Omega. Sigma starts with Omega-M on the off tank, and Omega with Omega-F on the main tank; neither carries the Dynamis an earlier part would have left.");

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
        if (ImGui.RadioButton("Auto##p5rdeye", v == null)) Overrides.EyeSpawn = null;
        foreach (var (name, eye) in new[] { ("North", NorthSouth.North), ("East", NorthSouth.East), ("South", NorthSouth.South), ("West", NorthSouth.West) })
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{name}##p5rdeye", v == eye)) Overrides.EyeSpawn = eye;
        }
    }

    private void DrawSwivelCannon()
    {
        var v = Overrides.SwivelCannonSide;
        SettingsGrid.Row("Swivel Cannon:");
        if (ImGui.RadioButton("Auto##p5rdswivel", v == null)) Overrides.SwivelCannonSide = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Left##p5rdswivel", v == Side.Left)) Overrides.SwivelCannonSide = Side.Left;
        ImGui.SameLine();
        if (ImGui.RadioButton("Right##p5rdswivel", v == Side.Right)) Overrides.SwivelCannonSide = Side.Right;
    }

    private void DrawNewNorthA()
    {
        SettingsGrid.Row("New north (A — sigma resolve):");
        if (ImGui.RadioButton("Auto##p5rdnorthA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##p5rdnorthA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }

    private void DrawNewNorthB()
    {
        SettingsGrid.Row("New north (B — second half):");
        if (ImGui.RadioButton("Auto##p5rdnorthB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##p5rdnorthB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawTetherAssignment()
    {
        var t = Overrides.Tether.Effective(editingSeat);
        SettingsGrid.PlayerRow("tether:");
        if (ImGui.RadioButton("Auto##p5rdtether", t == null)) SetTether(null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Close any##p5rdtether", t == PlayerTetherAssignment.CloseAny)) SetTether(PlayerTetherAssignment.CloseAny);
        ImGui.SameLine();
        if (ImGui.RadioButton("Close inner##p5rdtether", t == PlayerTetherAssignment.CloseInner)) SetTether(PlayerTetherAssignment.CloseInner);
        ImGui.SameLine();
        if (ImGui.RadioButton("Close outer##p5rdtether", t == PlayerTetherAssignment.CloseOuter)) SetTether(PlayerTetherAssignment.CloseOuter);
        if (ImGui.RadioButton("Far any##p5rdtether", t == PlayerTetherAssignment.FarAny)) SetTether(PlayerTetherAssignment.FarAny);
        ImGui.SameLine();
        if (ImGui.RadioButton("Far inner##p5rdtether", t == PlayerTetherAssignment.FarInner)) SetTether(PlayerTetherAssignment.FarInner);
        ImGui.SameLine();
        if (ImGui.RadioButton("Far outer##p5rdtether", t == PlayerTetherAssignment.FarOuter)) SetTether(PlayerTetherAssignment.FarOuter);
    }

    private void SetTether(PlayerTetherAssignment? value) => Overrides.Tether.Set(editingSeat, value);

    private void DrawMonitor()
    {
        var m = Overrides.Monitor.Effective(editingSeat);
        SettingsGrid.PlayerRow("monitor:");
        if (ImGui.RadioButton("Auto##p5rdmon", m == null)) Overrides.Monitor.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##p5rdmon", m == true)) Overrides.Monitor.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rdmon", m == false)) Overrides.Monitor.Set(editingSeat, false);
    }

    private void DrawDeltaHelloWorld()
    {
        var h = Overrides.DeltaHelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (ImGui.RadioButton("Auto##p5rddhw", h == null)) Overrides.DeltaHelloWorld.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Near##p5rddhw", h == DeltaHelloWorldOption.Near)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton("Far##p5rddhw", h == DeltaHelloWorldOption.Far)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.Far);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rddhw", h == DeltaHelloWorldOption.No)) Overrides.DeltaHelloWorld.Set(editingSeat, DeltaHelloWorldOption.No);
    }

    private void DrawBeyondDefence()
    {
        var b = Overrides.BeyondDefence.Effective(editingSeat);
        SettingsGrid.PlayerRow("Beyond Defence:");
        if (ImGui.RadioButton("Auto##p5rdbd", b == null)) Overrides.BeyondDefence.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##p5rdbd", b == true)) Overrides.BeyondDefence.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rdbd", b == false)) Overrides.BeyondDefence.Set(editingSeat, false);
    }

    private void DrawCloseFar()
    {
        var v = Overrides.CloseFarTether;
        SettingsGrid.Row("Tether range:");
        if (ImGui.RadioButton("Auto##p5rdcf", v == null)) Overrides.CloseFarTether = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Mid##p5rdcf", v == TopP5SigmaGlitch.Mid)) Overrides.CloseFarTether = TopP5SigmaGlitch.Mid;
        ImGui.SameLine();
        if (ImGui.RadioButton("Far##p5rdcf", v == TopP5SigmaGlitch.Far)) Overrides.CloseFarTether = TopP5SigmaGlitch.Far;
    }

    private void DrawTowerNorthFlip()
    {
        var v = Overrides.TowerNorthFlip;
        SettingsGrid.Row("Tower-north flip:");
        if (ImGui.RadioButton("Auto##p5rdflip", v == null)) Overrides.TowerNorthFlip = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##p5rdflip", v == true)) Overrides.TowerNorthFlip = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rdflip", v == false)) Overrides.TowerNorthFlip = false;
    }

    private void DrawSpinnerRotation()
    {
        var v = Overrides.SpinnerRotation;
        SettingsGrid.Row("Spinner rotation:");
        if (ImGui.RadioButton("Auto##p5rdspin", v == null)) Overrides.SpinnerRotation = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("CW##p5rdspin", v == Rotation.Clockwise)) Overrides.SpinnerRotation = Rotation.Clockwise;
        ImGui.SameLine();
        if (ImGui.RadioButton("CCW##p5rdspin", v == Rotation.CounterClockwise)) Overrides.SpinnerRotation = Rotation.CounterClockwise;
    }

    private void DrawOmegaFForm()
    {
        var v = Overrides.OmegaFForm;
        SettingsGrid.Row("Omega-F form:");
        if (ImGui.RadioButton("Auto##p5rdform", v == null)) Overrides.OmegaFForm = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Leg blades##p5rdform", v == OmegaAttack.Legs)) Overrides.OmegaFForm = OmegaAttack.Legs;
        ImGui.SameLine();
        if (ImGui.RadioButton("Staff##p5rdform", v == OmegaAttack.Staff)) Overrides.OmegaFForm = OmegaAttack.Staff;
    }

    private void DrawSigmaHelloWorld()
    {
        var h = Overrides.SigmaHelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (ImGui.RadioButton("Auto##p5rdshw", h == null)) Overrides.SigmaHelloWorld.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Near##p5rdshw", h == SigmaHelloWorldOption.Near)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton("Far##p5rdshw", h == SigmaHelloWorldOption.Far)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.Far);
        ImGui.SameLine();
        if (ImGui.RadioButton("None##p5rdshw", h == SigmaHelloWorldOption.No)) Overrides.SigmaHelloWorld.Set(editingSeat, SigmaHelloWorldOption.No);
    }

    private void DrawDynamis()
    {
        var d = Overrides.Dynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("start with Dynamis:");
        if (ImGui.RadioButton("Auto##p5rddyn", d == null)) Overrides.Dynamis.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##p5rddyn", d == true)) Overrides.Dynamis.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rddyn", d == false)) Overrides.Dynamis.Set(editingSeat, false);
    }

    private static void DrawAttack(string label, string suffix,
                                   OmegaAttack optionA, string nameA,
                                   OmegaAttack optionB, string nameB,
                                   Func<OmegaAttack?> get, Action<OmegaAttack?> set)
    {
        var v = get();
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto##p5rd{suffix}", v == null)) set(null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameA}##p5rd{suffix}", v == optionA)) set(optionA);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameB}##p5rd{suffix}", v == optionB)) set(optionB);
    }

    private void DrawWaveCannon()
    {
        var v = Overrides.FirstWaveCannonFront;
        SettingsGrid.Row("Diffuse Wave Cannon:");
        if (ImGui.RadioButton("Auto##p5rdwc", v == null)) Overrides.FirstWaveCannonFront = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Horizontal##p5rdwc", v == false)) Overrides.FirstWaveCannonFront = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("Vertical##p5rdwc", v == true)) Overrides.FirstWaveCannonFront = true;
    }

    private void DrawMonitorSide()
    {
        var v = Overrides.MonitorSide;
        SettingsGrid.Row("Monitor side:");
        if (ImGui.RadioButton("Auto##p5rdomon", v == null)) Overrides.MonitorSide = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Left##p5rdomon", v == MonitorSide.Left)) Overrides.MonitorSide = MonitorSide.Left;
        ImGui.SameLine();
        if (ImGui.RadioButton("Right##p5rdomon", v == MonitorSide.Right)) Overrides.MonitorSide = MonitorSide.Right;
    }

    private void DrawBeetleSpawn()
    {
        SettingsGrid.Row("Beetle spawn:");
        if (ImGui.RadioButton("Auto##p5rdbeetle", Overrides.BettleSpawnDirection == null)) Overrides.BettleSpawnDirection = null;
        foreach (var d in Direction.Cardinal)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##p5rdbeetle", Overrides.BettleSpawnDirection == d)) Overrides.BettleSpawnDirection = d;
        }
    }

    private void DrawExtraDynamis()
    {
        var v = Overrides.ExtraDynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("extra dynamis stack:");
        if (ImGui.RadioButton("Auto##p5rdxdyn", v == null)) Overrides.ExtraDynamis.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##p5rdxdyn", v == false)) Overrides.ExtraDynamis.Set(editingSeat, false);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##p5rdxdyn", v == true)) Overrides.ExtraDynamis.Set(editingSeat, true);
    }

    private void DrawHelloWorldOrder()
    {
        var v = Overrides.HelloWorldOrder.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World order:");
        if (ImGui.RadioButton("Auto##p5rdhwo", v == null)) SetOrder(null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Any##p5rdhwo", v == HelloWorldOrderOption.Any)) SetOrder(HelloWorldOrderOption.Any);
        ImGui.SameLine();
        if (ImGui.RadioButton("First##p5rdhwo", v == HelloWorldOrderOption.First)) SetOrder(HelloWorldOrderOption.First);
        ImGui.SameLine();
        if (ImGui.RadioButton("Second##p5rdhwo", v == HelloWorldOrderOption.Second)) SetOrder(HelloWorldOrderOption.Second);
        ImGui.SameLine();
        if (ImGui.RadioButton("None##p5rdhwo", v == HelloWorldOrderOption.None)) SetOrder(HelloWorldOrderOption.None);
    }

    private void DrawHelloWorldType()
    {
        var v = Overrides.HelloWorldType.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World type:");
        if (ImGui.RadioButton("Auto##p5rdhwt", v == null)) Overrides.HelloWorldType.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Near##p5rdhwt", v == HelloWorldTypeOption.Near)) Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton("Far##p5rdhwt", v == HelloWorldTypeOption.Far)) Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Far);
    }

    private void SetOrder(HelloWorldOrderOption? option) => Overrides.HelloWorldOrder.Set(editingSeat, option);

    private void DrawForceButtons()
    {
        var who = PerRole.SeatsActive ? $" ({SettingsGrid.RoleLabel(editingSeat)})" : "";
        if (ImGui.Button($"Force take Omega's monitor{who}"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.Second);
        }
        ImGui.SameLine();
        if (ImGui.Button($"Force take Omega's tether{who}"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.First);
        }
    }
}
