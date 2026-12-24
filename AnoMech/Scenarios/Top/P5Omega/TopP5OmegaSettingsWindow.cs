using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaSettingsWindow
{
    public TopP5OmegaStateOverrides Overrides { get; } = new();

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
        if (SettingsGrid.Begin("##p5omega"))
        {
            DrawAttack("First F attack:",  "1f", OmegaAttack.Legs,   "Legs",   OmegaAttack.Staff,  "Staff",
                       () => Overrides.FirstFAttack,  v => Overrides.FirstFAttack  = v);
            DrawAttack("First M attack:",  "1m", OmegaAttack.Sword,  "Sword",  OmegaAttack.Shield, "Shield",
                       () => Overrides.FirstMAttack,  v => Overrides.FirstMAttack  = v);
            DrawAttack("Second F attack:", "2f", OmegaAttack.Legs,   "Legs",   OmegaAttack.Staff,  "Staff",
                       () => Overrides.SecondFAttack, v => Overrides.SecondFAttack = v);
            DrawAttack("Second M attack:", "2m", OmegaAttack.Sword,  "Sword",  OmegaAttack.Shield, "Shield",
                       () => Overrides.SecondMAttack, v => Overrides.SecondMAttack = v);
            DrawWaveCannon();
            DrawMonitorSide();
            DrawBeetleSpawn();
            if (solo)
            {
                DrawExtraDynamis();
                DrawHelloWorldOrder();
                DrawHelloWorldType();
                DrawForceButtons();
            }
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5omegaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##omegaseat", editingSeat);
            DrawExtraDynamis();
            DrawHelloWorldOrder();
            DrawHelloWorldType();
            DrawForceButtons();
            SettingsGrid.ForcedRecapRow("Hello World set:", Overrides.HelloWorldOrder);
            SettingsGrid.ForcedRecapRow("Extra dynamis set:", Overrides.ExtraDynamis);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.FirstFAttack = null;
        Overrides.FirstMAttack = null;
        Overrides.SecondFAttack = null;
        Overrides.SecondMAttack = null;
        Overrides.FirstWaveCannonFront = null;
        Overrides.MonitorSide = null;
        Overrides.BettleSpawnDirection = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.ExtraDynamis.Clear();
        Overrides.HelloWorldOrder.Clear();
        Overrides.HelloWorldType.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.ExtraDynamis.Mine = null;
        Overrides.HelloWorldOrder.Mine = null;
        Overrides.HelloWorldType.Mine = null;
    }

    private static void DrawAttack(string label, string suffix,
                                   OmegaAttack optionA, string nameA,
                                   OmegaAttack optionB, string nameB,
                                   Func<OmegaAttack?> get, Action<OmegaAttack?> set)
    {
        var v = get();
        SettingsGrid.Row(label);
        if (SettingsGrid.Option($"Auto##{suffix}",    v == null))     set(null);
        if (SettingsGrid.Option($"{nameA}##{suffix}", v == optionA))  set(optionA);
        if (SettingsGrid.Option($"{nameB}##{suffix}", v == optionB))  set(optionB);
    }

    private void DrawWaveCannon()
    {
        var v = Overrides.FirstWaveCannonFront;
        SettingsGrid.Row("Diffuse Wave Cannon:");
        if (SettingsGrid.Option("Auto##wc",       v == null))  Overrides.FirstWaveCannonFront = null;
        if (SettingsGrid.Option("Horizontal##wc", v == false)) Overrides.FirstWaveCannonFront = false;
        if (SettingsGrid.Option("Vertical##wc",   v == true))  Overrides.FirstWaveCannonFront = true;
    }

    private void DrawMonitorSide()
    {
        var v = Overrides.MonitorSide;
        SettingsGrid.Row("Monitor side:");
        if (SettingsGrid.Option("Auto##mon",  v == null))               Overrides.MonitorSide = null;
        if (SettingsGrid.Option("Left##mon",  v == MonitorSide.Left))   Overrides.MonitorSide = MonitorSide.Left;
        if (SettingsGrid.Option("Right##mon", v == MonitorSide.Right))  Overrides.MonitorSide = MonitorSide.Right;
    }

    private void DrawBeetleSpawn()
    {
        SettingsGrid.Row("Beetle spawn:");
        if (SettingsGrid.Option("Auto##beetle", Overrides.BettleSpawnDirection == null)) Overrides.BettleSpawnDirection = null;
        foreach (var d in Direction.Cardinal)
        {
            if (SettingsGrid.Option($"{d.Name()}##beetle", Overrides.BettleSpawnDirection == d)) Overrides.BettleSpawnDirection = d;
        }
    }

    private void DrawExtraDynamis()
    {
        var v = Overrides.ExtraDynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("extra dynamis stack:");
        if (SettingsGrid.Option("Auto##dyn", v == null))  Overrides.ExtraDynamis.Set(editingSeat, null);
        if (SettingsGrid.Option("No##dyn",   v == false)) Overrides.ExtraDynamis.Set(editingSeat, false);
        if (SettingsGrid.Option("Yes##dyn",  v == true))  Overrides.ExtraDynamis.Set(editingSeat, true);
    }

    private void DrawHelloWorldOrder()
    {
        var v = Overrides.HelloWorldOrder.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World order:");
        if (SettingsGrid.Option("Auto##hwo",   v == null))                          SetOrder(null);
        if (SettingsGrid.Option("Any##hwo",    v == HelloWorldOrderOption.Any))     SetOrder(HelloWorldOrderOption.Any);
        if (SettingsGrid.Option("First##hwo",  v == HelloWorldOrderOption.First))   SetOrder(HelloWorldOrderOption.First);
        if (SettingsGrid.Option("Second##hwo", v == HelloWorldOrderOption.Second))  SetOrder(HelloWorldOrderOption.Second);
        if (SettingsGrid.Option("None##hwo",   v == HelloWorldOrderOption.None))    SetOrder(HelloWorldOrderOption.None);
    }

    private void DrawHelloWorldType()
    {
        var v = Overrides.HelloWorldType.Effective(editingSeat);
        SettingsGrid.PlayerRow("Hello World type:");
        if (SettingsGrid.Option("Auto##hwt", v == null))                        Overrides.HelloWorldType.Set(editingSeat, null);
        if (SettingsGrid.Option("Near##hwt", v == HelloWorldTypeOption.Near))   Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Near);
        if (SettingsGrid.Option("Far##hwt",  v == HelloWorldTypeOption.Far))    Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Far);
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
