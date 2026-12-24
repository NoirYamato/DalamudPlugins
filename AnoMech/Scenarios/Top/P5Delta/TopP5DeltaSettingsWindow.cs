using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaSettingsWindow
{
    public TopP5DeltaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
#if !DEBUG
        if (!solo)
        {
            if (SettingsGrid.Begin("##p5delta"))
            {
                DrawAutomarkers();
                SettingsGrid.End();
            }
            SettingsGrid.Note("Everything else is per player: pick a seat below.");
            return;
        }
#endif
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p5delta"))
        {
#if DEBUG
            DrawEyeSpawn();
            DrawSwivelCannon();
#endif
            DrawAutomarkers();
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5deltaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##deltaseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Tethers set:", Overrides.Tether);
            SettingsGrid.ForcedRecapRow("Monitor set:", Overrides.Monitor);
            SettingsGrid.ForcedRecapRow("Hello World set:", Overrides.HelloWorld);
            SettingsGrid.ForcedRecapRow("Beyond Defence set:", Overrides.BeyondDefence);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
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
        DrawHelloWorld();
        if (closeOnly) ImGui.EndDisabled();

        if (bdOnly) ImGui.BeginDisabled();
        DrawBeyondDefence();
        if (bdOnly) ImGui.EndDisabled();
    }

    private void DrawAutomarkers() => Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);

    private void ResetFight()
    {
#if DEBUG
        Overrides.EyeSpawn = null;
        Overrides.SwivelCannonSide = null;
#endif
    }

    private void ResetPerPlayer()
    {
        Overrides.Tether.Clear();
        Overrides.Monitor.Clear();
        Overrides.HelloWorld.Clear();
        Overrides.BeyondDefence.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Tether.Mine = null;
        Overrides.Monitor.Mine = null;
        Overrides.HelloWorld.Mine = null;
        Overrides.BeyondDefence.Mine = null;
    }

#if DEBUG
    private void DrawEyeSpawn()
    {
        var mode = 0;
        if (Overrides.EyeSpawn == NorthSouth.North) mode = 1;
        if (Overrides.EyeSpawn == NorthSouth.South) mode = 2;
        if (Overrides.EyeSpawn == NorthSouth.East) mode = 3;
        if (Overrides.EyeSpawn == NorthSouth.West) mode = 4;
        SettingsGrid.Row("Eye spawn:");
        if (SettingsGrid.Option("Auto##eye",  mode == 0)) Overrides.EyeSpawn = null;
        if (SettingsGrid.Option("North##eye", mode == 1)) Overrides.EyeSpawn = NorthSouth.North;
        if (SettingsGrid.Option("East##eye",  mode == 3)) Overrides.EyeSpawn = NorthSouth.East;
        if (SettingsGrid.Option("South##eye", mode == 2)) Overrides.EyeSpawn = NorthSouth.South;
        if (SettingsGrid.Option("West##eye",  mode == 4)) Overrides.EyeSpawn = NorthSouth.West;
    }

    private void DrawSwivelCannon()
    {
        var mode = Overrides.SwivelCannonSide == null ? 0
            : Overrides.SwivelCannonSide == Side.Left ? 1
            : 2;
        SettingsGrid.Row("Swivel Cannon:");
        if (SettingsGrid.Option("Auto##swivel",  mode == 0)) Overrides.SwivelCannonSide = null;
        if (SettingsGrid.Option("Left##swivel",  mode == 1)) Overrides.SwivelCannonSide = Side.Left;
        if (SettingsGrid.Option("Right##swivel", mode == 2)) Overrides.SwivelCannonSide = Side.Right;
    }
#endif

    private void DrawTetherAssignment()
    {
        var t = Overrides.Tether.Effective(editingSeat);
        SettingsGrid.PlayerRow("tether:");
        if (SettingsGrid.Option("Auto##tether",        t == null))                             SetTether(null);
        if (SettingsGrid.Option("Close any##tether",   t == PlayerTetherAssignment.CloseAny))   SetTether(PlayerTetherAssignment.CloseAny);
        if (SettingsGrid.Option("Close inner##tether", t == PlayerTetherAssignment.CloseInner)) SetTether(PlayerTetherAssignment.CloseInner);
        if (SettingsGrid.Option("Close outer##tether", t == PlayerTetherAssignment.CloseOuter)) SetTether(PlayerTetherAssignment.CloseOuter);
        if (SettingsGrid.Option("Far any##tether",     t == PlayerTetherAssignment.FarAny))     SetTether(PlayerTetherAssignment.FarAny);
        if (SettingsGrid.Option("Far inner##tether",   t == PlayerTetherAssignment.FarInner))   SetTether(PlayerTetherAssignment.FarInner);
        if (SettingsGrid.Option("Far outer##tether",   t == PlayerTetherAssignment.FarOuter))   SetTether(PlayerTetherAssignment.FarOuter);
    }

    private void SetTether(PlayerTetherAssignment? value) => Overrides.Tether.Set(editingSeat, value);

    private void DrawMonitor()
    {
        var m = Overrides.Monitor.Effective(editingSeat);
        SettingsGrid.PlayerRow("monitor:");
        if (SettingsGrid.Option("Auto##mon", m == null))  Overrides.Monitor.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##mon",  m == true))  Overrides.Monitor.Set(editingSeat, true);
        if (SettingsGrid.Option("No##mon",   m == false)) Overrides.Monitor.Set(editingSeat, false);
    }

    private void DrawHelloWorld()
    {
        var h = Overrides.HelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (SettingsGrid.Option("Auto##hw", h == null))                  Overrides.HelloWorld.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##hw", h == HelloWorldOption.Near)) Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Near);
        if (SettingsGrid.Option("Far##hw",  h == HelloWorldOption.Far))  Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Far);
        if (SettingsGrid.Option("No##hw",   h == HelloWorldOption.No))   Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.No);
    }

    private void DrawBeyondDefence()
    {
        var b = Overrides.BeyondDefence.Effective(editingSeat);
        SettingsGrid.PlayerRow("Beyond Defence:");
        if (SettingsGrid.Option("Auto##bd", b == null))  Overrides.BeyondDefence.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##bd",  b == true))  Overrides.BeyondDefence.Set(editingSeat, true);
        if (SettingsGrid.Option("No##bd",   b == false)) Overrides.BeyondDefence.Set(editingSeat, false);
    }
}
