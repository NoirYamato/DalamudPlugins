using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using Part = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanPart;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// What a run that starts part way through (Start from) finds: who stands where, the statuses and the casts still running,
// as a run from his arrival has them by then.
public sealed partial class DsrP5KingThordanScenario
{
    private static EnemySpawnConfig King(Part part, Placement at) => new(
        BNpcBaseId: BNpcBaseId.KingThordanP5,
        NameId: BNpcNameId.KingThordan,
        Level: Level,
        Targetable: part is Part.Wrath or Part.Death,
        Visibility: part is Part.Opening or Part.Meteors or Part.SecondBusters ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
        Placement: at,
        InitialModeAttributeFlags: 0x10,
        LayoutId: LayoutId.KingThordanP5,
        Appearance: Appearance.KingThordan,
        Statuses: part == Part.Opening ? null : [new SpawnStatus(StatusId.LightOfAscalon, 1)],
        AnimationState: part == Part.Opening ? (byte)0 : (byte)0x11);

    private Placement KingStands() => state.StartsWith is Part.Doom or Part.Meteors
        ? state.Death.Thordan.Apply(new Placement(new Vector3(0f, 0f, -25f), 0f))
        : new Placement(Vector3.Zero, 0f);

    // The off tank has him by the end of the first Mights, whichever way the tanks took them.
    private PartyRole HeldFirstBy() => state.StartsWith <= Part.Quaga ? MainTank : OffTank;

    // The knights and dragons in sight as the run starts, by BNpcBase.
    private Placement? Standing(uint baseId)
    {
        var north = new Placement(new Vector3(0f, 0f, -9f), 0f);
        var south = new Placement(new Vector3(0f, 0f, 9f), MathF.PI);
        return state.StartsWith switch
        {
            Part.Opening when baseId == BNpcBaseId.Vedrfolnir => new Placement(new Vector3(0f, 0f, 14f), MathF.PI),
            Part.Quaga when baseId == BNpcBaseId.SerGrinnaux => state.Wrath.Vedrfolnir.Apply(state.Wrath.GrinnauxNearVedrfolnir ? north : south),
            Part.Quaga when baseId == BNpcBaseId.SerCharibert => state.Wrath.Vedrfolnir.Apply(state.Wrath.GrinnauxNearVedrfolnir ? south : north),
            Part.Doom or Part.Meteors when baseId == BNpcBaseId.SerGrinnaux => state.Death.Guerrique.Apply(new Placement(Vector3.Zero, 0f)),
            Part.Doom or Part.Meteors when baseId == BNpcBaseId.SerCharibert
                => state.Death.Guerrique.Apply(new Placement(new Vector3(9f, 0f, 0f), -MathF.PI / 2f)),
            Part.Doom or Part.Meteors when baseId == BNpcBaseId.SerNoudenet => state.Death.Guerrique.Apply(south),
            Part.Doom when baseId == BNpcBaseId.VidofnirP5 => state.Death.Darkscale.Apply(new Placement(new Vector3(-23f, 0f, 0f), MathF.PI / 2f)),
            _ => null,
        };
    }

    private void FindTheFightAsItIs()
    {
        world.Events.Add(0f, () =>
        {
            foreach (var knight in new[] { court.Grinnaux, court.Charibert, court.Noudenet, court.Vidofnir })
                if (knight is not null && state.StartsWith != Part.Opening && Standing(knight.BNpcBaseId) is not null)
                    knight.SetVisibleInEnemyList(true);
        });
        switch (state.StartsWith)
        {
            case Part.Quaga when hostsWrath:
                wrath.FindPuddles([.. P5Geometry.LiquidHeavens.Select(at => state.Wrath.Vedrfolnir.Apply(new Vector3(at.X, 0f, at.Y)))], state.StartsAt - WrathClock);
                var flare = state.Wrath.Vedrfolnir.Apply(new Vector3(P5Geometry.LastAltarFlare.X, 0f, P5Geometry.LastAltarFlare.Y));
                OnceThere(court.Charibert, knight => knight.CastFromHelper(DsrP5Actions.AltarFlareUnderWay, flare, at: new Placement(flare, 0f)));
                // The dragons are gone from sight, and from the enemy list a little later.
                world.Events.Add(0f, () => Each([court.Vedrfolnir, court.Vidofnir, court.Darkscale], dragon => dragon.SetVisibleInEnemyList(true)));
                break;
            case Part.Death:
                Give(MainTank, P5StatusId.SlashingResistanceDown, HeelLandedAt + P5Duration.SlashingResistanceDown - state.StartsAt);
                break;
            case Part.Doom:
                world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Death.Eye.Index());
                foreach (var seat in state.Death.Doomed) Give(seat, StatusId.Doom, DoomedAt + P5Duration.Doom - state.StartsAt);
                foreach (var at in P5Geometry.Wings)
                {
                    var spot = state.Death.Guerrique.Apply(new Vector3(at.X, 0f, at.Y));
                    death.Wings.Add(spot);
                    OnceThere(court.Vidofnir, dragon => dragon.CastFromHelper(DsrP5Actions.WingsOfSalvationUnderWay, spot, at: new Placement(spot, MathF.PI)));
                }
                break;
            case Part.Meteors:
                foreach (var seat in PerRole.All) Give(seat, StatusId.FireResistanceDownII, HeavensflameAt + P5Duration.FireResistanceDown - state.StartsAt);
                OnceThere(court.Noudenet, knight => knight.Cast(DsrP5Actions.HolyMeteorUnderWay));
                break;
        }
    }

    private const float LookAgainIn = 0.05f;

    // The client drops a cast sent before it has whoever casts it, and has the zone's helpers no later than the court.
    private void OnceThere(SimEnemy? caster, Action<SimEnemy> act)
    {
        if (caster is null || caster.PacketSpawnFailed || !caster.IsActive) return;
        if (caster.PacketSpawnPending) world.Events.Add(LookAgainIn, () => OnceThere(caster, act));
        else act(caster);
    }

    private const float HeelLandedAt = 72.4f;
    private const float DoomedAt = 97.09f;

    private void Give(PartyRole seat, ushort status, float left)
        => world.Events.Add(0f, () => world.Party.Get(seat)?.AddStatus(status, left));
}
