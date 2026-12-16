using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;
using Actions = AnoMech.Scenarios.Fru.FruActions;
using P2Actions = AnoMech.Scenarios.Fru.P2Usurper.FruP2Actions;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// Mirror, Mirror: three frozen mirrors on the rim, one blue and two red. The Usurper takes her stand 8 y out opposite
// the blue one and kicks with it (Scythe Kick, safe only beside her or it); the red ones kick after a 10 s bar. Each
// kicker's House of Light then goes at its four nearest, and Banish III pairs the supports or the DPS, or spreads
// everyone.
public sealed partial class FruP2UsurperScenario
{
    public const float UsurperFromTheMiddle = 8f;

    private SimEnemy? blueMirror;
    private readonly List<SimEnemy> redMirrors = [];

    private void ResetMirrorMirror()
    {
        blueMirror = null;
        redMirrors.Clear();
    }

    public static Vector3 UsurpersStand(int blueMirror) => OnRing(blueMirror + 4, UsurperFromTheMiddle);

    private void MirrorMirror()
    {
        clock.Add(90.05f, () => usurper?.Cast(P2Actions.MirrorMirror));
        clock.Add(90.05f, () => autos.HoldUntil(clock.RunTime(95.41f)));
        clock.Add(91.0f, () => ShowMirrors(P2MapEffect.BlueMirror, P2MapEffect.RedMirror));
        clock.Add(93.03f, SpawnFrozenMirrors);
        clock.Add(93.1f, () => usurper?.KeepFacing(null));
        clock.Add(93.1f, () => DashStart(usurper, UsurpersStand(state.BlueMirror)));
        clock.Add(93.77f, () => DashArrive(usurper, UsurpersStand(state.BlueMirror)));
        clock.Add(93.77f, () => TakesHerTarget(follow: false));
        clock.Add(101.22f, () => usurper?.Cast(P2Actions.UsurpersScytheKick));
        clock.Add(101.22f, () => autos.HoldUntil(clock.RunTime(107.49f)));
        clock.Add(107.27f, () => blueMirror?.Cast(P2Actions.ReflectedScytheKick));
        clock.Add(107.27f, () => redMirrors.ForEach(mirror => mirror.Cast(P2Actions.ReflectedScytheKickCast)));
        clock.Add(107.85f, () => HouseOfLightOnNearest(blueMirror, MirrorSpot(state.BlueMirror), 4));
        clock.Add(107.94f, () => HouseOfLightOnNearest(usurper, usurper?.Position ?? Vector3.Zero, 4));
        clock.Add(108.5f, () => TakesHerTarget(follow: true));
        clock.Add(117.84f, () =>
        {
            foreach (var mirror in redMirrors) HouseOfLightOnNearest(mirror, mirror.Position, 4);
        });
        clock.Add(118.0f, HideMirrors);
        clock.Add(118.38f, () => usurper?.Cast(state.FirstBanish == FruP2Banish.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: BanishLock));
        clock.Add(118.38f, () => usurper?.VoiceLine(VoiceLineId.Banish));
        clock.Add(118.38f, () => autos.HoldUntil(clock.RunTime(124.65f)));
        clock.Add(123.47f, FirstBanish);
    }

    private static Vector3 MirrorSpot(int eighth) => OnRing(eighth, FruP2UsurperState.MirrorRing);

    // UNVERIFIED: when in the bar the mirrors light up, and when they go.
    private void ShowMirrors(uint blue, uint red)
    {
        world.Map.AddEffect(blue, (byte)(P2MapEffect.FirstMirror + state.BlueMirror));
        foreach (var eighth in state.RedMirrorOctants)
            world.Map.AddEffect(red, (byte)(P2MapEffect.FirstMirror + eighth));
    }

    private SimEnemy? SpawnFrozenMirror(int eighth) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: P2BNpcBaseId.FrozenMirror,
        NameId: P2BNpcNameId.FrozenMirror,
        Level: Level,
        Targetable: false,
        EnemyList: EnemyListMode.Never,
        Placement: new Placement(MirrorSpot(eighth), FacingTheMiddle(eighth))));

    private void SpawnFrozenMirrors()
    {
        blueMirror = SpawnFrozenMirror(state.BlueMirror);
        redMirrors.Clear();
        foreach (var eighth in state.RedMirrorOctants)
            if (SpawnFrozenMirror(eighth) is { } mirror) redMirrors.Add(mirror);
    }

    private void HideMirrors()
    {
        ShowMirrors(P2MapEffect.MirrorHide, P2MapEffect.MirrorHide);
        if (blueMirror is { Dead: false } blue) blue.FadeOut();
        foreach (var mirror in redMirrors.Where(mirror => !mirror.Dead)) mirror.FadeOut();
        blueMirror = null;
        redMirrors.Clear();
    }

    private void FirstBanish()
    {
        if (usurper is null) return;
        var pairs = state.FirstBanish == FruP2Banish.Pairs;
        foreach (var member in LivingMembers())
            if (member is ISimPartyMember { Role: var role } && state.FirstBanishTargets(role))
                usurper.CastFromHelper(pairs ? Actions.BanishPairs : Actions.BanishSpread, member, at: usurper.Placement());
    }
}
