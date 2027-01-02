using System;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace AnoMech.Core.Native.Implementations;

// Keeps the client from asking a dead player "Return to starting point?" during a stay: its Yes
// starts a zone transition at once, which the guard has to stop the game for. Held by the client's
// own switch, under which UIState's Revive stays at Alive: no prompt, no "Starting Point"
// notification, and no return by itself in the duties that have one.
internal sealed unsafe class ReturnPrompt
{
    // Three functions of Revive's in a row: reset and close, switch off, switch on. Matched whole, as
    // together they also say where its state and its switch are.
    private const string ResetAndCloseSignature =
        "83 79 10 03 74 10 C7 41 10 00 00 00 00 C6 41 2C 00 E9 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC CC " +
        "C6 41 2F 00 C3 CC CC CC CC CC CC CC CC CC CC CC " +
        "C6 41 2F 01 E9";
    private const int StateAt = 0x10;
    private const int HeldAt = 0x2F;
    private const byte Held = 1;
    private const string MayOpen = "The return prompt may open on a death in this stay";

    private readonly Func<nint> find;
    private readonly Action<nint>? resetAndClose;
    // Null outside a stay, and through one whose client isn't the one this knows.
    private byte* revive;
    private byte heldBefore;
    private bool undoneLogged;

    public ReturnPrompt() : this(Find, ScanResetAndClose()) { }

    internal ReturnPrompt(Func<nint> find, Action<nint>? resetAndClose)
    {
        this.find = find;
        this.resetAndClose = resetAndClose;
    }

    // Before the zone is loaded, so that the value kept is the inn's whatever a load does. The filter is
    // up by then, so nothing may be thrown.
    public void Begin()
    {
        if (revive != null) return;
        if (resetAndClose == null)
        {
            DiagnosticLog.Warn($"[ReturnPrompt] {MayOpen}: this game version's code for it isn't known.");
            return;
        }
        try
        {
            var found = (byte*)find();
            if (found == null || *(int*)(found + StateAt) is < 0 or > (int)ReviveState.Reviving || found[HeldAt] > Held)
            {
                DiagnosticLog.Warn($"[ReturnPrompt] {MayOpen}: what should be the client's revive state doesn't read as one.");
                return;
            }
            revive = found;
            heldBefore = revive[HeldAt];
            undoneLogged = false;
            Hold();
            DiagnosticLog.Info($"[ReturnPrompt] Held for the stay (the switch read {heldBefore}).");
        }
        catch (Exception e)
        {
            DiagnosticLog.Warn($"[ReturnPrompt] {MayOpen}: {e}");
        }
    }

    public void Tick()
    {
        if (revive == null || revive[HeldAt] == Held) return;
        Hold();
        if (undoneLogged) return;
        undoneLogged = true;
        DiagnosticLog.Info("[ReturnPrompt] The client let it go during the stay; held again, logged once.");
    }

    public void End()
    {
        if (revive == null) return;
        resetAndClose!((nint)revive);
        revive[HeldAt] = heldBefore;
        revive = null;
        DiagnosticLog.Info("[ReturnPrompt] Given back to the client.");
    }

    // The switch alone wouldn't stop the answer to a window already open.
    private void Hold()
    {
        resetAndClose!((nint)revive);
        revive[HeldAt] = Held;
    }

    private static nint Find()
    {
        var ui = UIState.Instance();
        return ui == null ? 0 : (nint)(&ui->Revive);
    }

    private static Action<nint>? ScanResetAndClose()
        => Plugin.SigScanner.TryScanText(ResetAndCloseSignature, out var address)
            ? revive => ((delegate* unmanaged<nint, void>)address)(revive)
            : null;
}
