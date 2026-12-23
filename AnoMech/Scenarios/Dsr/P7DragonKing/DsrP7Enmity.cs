using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

// The top two places of Thordan's enmity: whom he is on, and whom he was on before, or the next seat alive. A Provoke
// takes the first place and leaves the second to whoever held it.
internal sealed class DsrP7Enmity
{
    private readonly SimWorld world;
    private readonly SimEnemy thordan;
    private SimCharacter? first;
    private SimCharacter? second;

    public DsrP7Enmity(SimWorld world, SimEnemy thordan, PartyRole first, PartyRole second)
    {
        this.world = world;
        this.thordan = thordan;
        this.second = world.Party.Get(second);
        thordan.SetProvokable(true);
        thordan.SetTarget(world.Party.Get(first), follow: false);
        this.first = thordan.Target;
    }

    public SimCharacter? First
    {
        get
        {
            Settle();
            return Living(first);
        }
    }

    public SimCharacter? Second
    {
        get
        {
            Settle();
            return Living(second);
        }
    }

    // He turns with his first, but for his casts and swings.
    public void Tick()
    {
        Settle();
        if (thordan.Targetable) thordan.KeepFacing(first);
    }

    private void Settle()
    {
        if (thordan.Target != first) (first, second) = (thordan.Target, first);
        if (Living(first) is null)
        {
            first = Living(second) ?? Next(null);
            if (thordan.Target != first) thordan.SetTarget(first, follow: false);
            second = null;
        }
        if (Living(second) is null || second == first) second = Next(first);
    }

    private SimCharacter? Next(SimCharacter? but) => PerRole.All.Select(world.Party.Get).FirstOrDefault(member => member != but && Living(member) is not null);

    private static SimCharacter? Living(SimCharacter? member) => member.IsAlive() ? member : null;
}
