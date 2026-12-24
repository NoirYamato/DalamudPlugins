using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// One press of the human's own: what it was and whom it went at.
internal readonly record struct TfvPress(SimCharacter By, uint ActionId, ActionRow Row, ulong TargetId)
{
    private const uint Spell = 2, Weaponskill = 3, Ability = 4;

    public bool IsAnAbility => Row.ActionCategory == Ability;
    public bool Heals => TfvPresses.Heals.Contains(ActionId);

    public bool WentAt(SimCharacter? one) => one is not null && (ulong)one.GameObjectId == TargetId;

    public bool Hits(SimEnemy? enemy) => WentAt(enemy) && Row is { ActionCategory: Spell or Weaponskill or Ability, CanTargetSelf: false, CanTargetParty: false };
}

// The human's presses the fight answers, heard from the client whether or not the sim resolves the player's actions, and settled
// on the run's next tick. The next run disposes of the last one's, as TEA's.
internal sealed class TfvPresses : IDisposable
{
    // Every healer's buttons that give health back at once or from then on.
    internal static readonly HashSet<uint> Heals =
    [
        120, 124, 131, 133, 135, 137, 140, 3569, 3570, 3571, 16531, 16534, 25862, 37010,
        185, 186, 188, 189, 190, 3583, 7434, 16537, 16543, 16546, 37013, 37014, 37015, 37016,
        3594, 3595, 3600, 3601, 3610, 3613, 3614, 7439, 8324, 16553, 16556, 16557, 25873, 25874, 25875, 37030,
        24284, 24286, 24291, 24292, 24296, 24298, 24299, 24302, 24303, 24310, 24318, 37034,
    ];

    private readonly SimWorld world;
    private readonly Rng itsRuns;
    private readonly IUserActions userActions;
    private readonly List<(uint ActionId, ulong TargetId)> heard = [];

    public event Action<TfvPress>? Pressed;

    public TfvPresses(SimWorld world)
    {
        this.world = world;
        itsRuns = world.Rng;
        userActions = Natives.UserActions;
        userActions.Acted += Hear;
    }

    public void Dispose()
    {
        userActions.Acted -= Hear;
        heard.Clear();
    }

    private void Hear(PlayerAction action)
    {
        if (!ReferenceEquals(world.Rng, itsRuns))
        {
            Dispose();
            return;
        }
        if (action is { Step: PlayerActionStep.Resolved, ActionType: ActionType.Action }) heard.Add((action.ActionId, PressTarget.Of(action)));
    }

    public void Tick()
    {
        if (heard.Count == 0) return;
        var pending = heard.ToList();
        heard.Clear();
        foreach (var (actionId, targetId) in pending)
        {
            if (world.Party.Player is not { } player || !player.IsAlive() || Natives.Data.Action(actionId) is not { } row) continue;
            Pressed?.Invoke(new TfvPress(player, actionId, row, targetId));
        }
    }
}
