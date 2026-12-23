using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

// An enemy's or an ally's health as its bar shows it. The sim holds none: whatever hangs on it comes at its own time.
public static class DsrHealth
{
    // The status list is the one packet that carries an actor's health. Sent with no slots it clears, on the client,
    // whatever the player's own actions put there, so it goes out from an event, ahead of the world's tick in the same
    // frame, which then sends the actor's own list with the health just set. UNVERIFIED that the client's bar follows.
    public static void Show(SimWorld world, SimEnemy? enemy, float share) => world.Events.Add(0f, () =>
    {
        if (enemy is not { Dead: false, PacketSpawnPending: false } || enemy.Proxy is not { Exists: true } proxy) return;
        proxy.ReceiveStatusList([], (uint)(proxy.MaxHealth * share), proxy.Mana, 0);
        enemy.StatusListChanged();
    });
}
