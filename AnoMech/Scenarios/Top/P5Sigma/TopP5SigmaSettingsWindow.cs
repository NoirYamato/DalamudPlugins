using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaSettingsWindow
{
    public TopP5SigmaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p5sigma"))
        {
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
            if (solo)
            {
                DrawHelloWorld();
                DrawDynamis();
            }
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5sigmaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##sigmaseat", editingSeat);
            DrawHelloWorld();
            DrawDynamis();
            SettingsGrid.ForcedRecapRow("Hello World set:", Overrides.HelloWorld);
            SettingsGrid.ForcedRecapRow("Dynamis set:", Overrides.Dynamis);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
#if DEBUG
        Overrides.NewNorthA = null;
        Overrides.NewNorthB = null;
#endif
        Overrides.CloseFarTether = null;
        Overrides.TowerNorthFlip = null;
        Overrides.SpinnerRotation = null;
        Overrides.OmegaFForm = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.HelloWorld.Clear();
        Overrides.Dynamis.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.HelloWorld.Mine = null;
        Overrides.Dynamis.Mine = null;
    }

#if DEBUG
    private void DrawNewNorthA()
    {
        SettingsGrid.Row("New north (A — sigma resolve):");
        if (SettingsGrid.Option("Auto##northA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##northA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }
#endif

    private void DrawCloseFar()
    {
        var v = Overrides.CloseFarTether;
        SettingsGrid.Row("Tether range:");
        if (SettingsGrid.Option("Auto##cf",  v == null))            Overrides.CloseFarTether = null;
        if (SettingsGrid.Option("Mid##cf", v == GlitchType.Mid))  Overrides.CloseFarTether = GlitchType.Mid;
        if (SettingsGrid.Option("Far##cf",   v == GlitchType.Far))    Overrides.CloseFarTether = GlitchType.Far;
    }

    private void DrawTowerNorthFlip()
    {
        var v = Overrides.TowerNorthFlip;
        SettingsGrid.Row("Tower-north flip:");
        if (SettingsGrid.Option("Auto##flip", v == null))  Overrides.TowerNorthFlip = null;
        if (SettingsGrid.Option("Yes##flip",  v == true))  Overrides.TowerNorthFlip = true;
        if (SettingsGrid.Option("No##flip",   v == false)) Overrides.TowerNorthFlip = false;
    }

#if DEBUG
    private void DrawNewNorthB()
    {
        SettingsGrid.Row("New north (B — second half):");
        if (SettingsGrid.Option("Auto##northB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##northB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawSpinnerRotation()
    {
        var v = Overrides.SpinnerRotation;
        SettingsGrid.Row("Spinner rotation:");
        if (SettingsGrid.Option("Auto##spin", v == null))                       Overrides.SpinnerRotation = null;
        if (SettingsGrid.Option("CW##spin",   v == Rotation.Clockwise))         Overrides.SpinnerRotation = Rotation.Clockwise;
        if (SettingsGrid.Option("CCW##spin",  v == Rotation.CounterClockwise))  Overrides.SpinnerRotation = Rotation.CounterClockwise;
    }

    private void DrawOmegaFForm()
    {
        var v = Overrides.OmegaFForm;
        SettingsGrid.Row("Omega-F form:");
        if (SettingsGrid.Option("Auto##form",       v == null))                  Overrides.OmegaFForm = null;
        if (SettingsGrid.Option("Leg blades##form", v == OmegaAttack.Legs))  Overrides.OmegaFForm = OmegaAttack.Legs;
        if (SettingsGrid.Option("Staff##form",      v == OmegaAttack.Staff))      Overrides.OmegaFForm = OmegaAttack.Staff;
    }

    private void DrawHelloWorld()
    {
        var h = Overrides.HelloWorld.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World:");
        if (SettingsGrid.Option("Auto##hw", h == null)) Overrides.HelloWorld.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##hw", h == HelloWorldOption.Near)) Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Near);
        if (SettingsGrid.Option("Far##hw",  h == HelloWorldOption.Far))  Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.Far);
        if (SettingsGrid.Option("None##hw", h == HelloWorldOption.No))   Overrides.HelloWorld.Set(editingSeat, HelloWorldOption.No);
    }

    private void DrawDynamis()
    {
        var d = Overrides.Dynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("Dynamis at the start:");
        if (SettingsGrid.Option("Auto##dyn", d == null))  Overrides.Dynamis.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##dyn",  d == true))  Overrides.Dynamis.Set(editingSeat, true);
        if (SettingsGrid.Option("No##dyn",   d == false)) Overrides.Dynamis.Set(editingSeat, false);
    }
}
