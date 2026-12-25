using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

// Malefic Quartering: the sides he shuts, and all that comes at a side.
public sealed partial class AmtSwordmasterScenario
{
    private const float FirstSidesHold = 55.77f, ThirdSidesHold = 208.82f;
    private const float ASideShutsAfter = 0.49f;

    // Each player's sides shut one after another, one status in place of the last, and all open again together.
    private void MaleficQuartering(float bar, float[] influences, float till, Func<PartyRole, AmtSides> shuts)
    {
        Bar(bar, ActionId.MaleficQuartering);
        for (var i = 0; i < influences.Length; i++)
        {
            var nth = i;
            clock.Add(influences[i], () =>
            {
                foreach (var role in world.Party.Seats.Roles)
                    if (world.Party.Living(role) is { } member && AmtSideExtensions.All.Where(shuts(role).Shuts).Skip(nth).Take(1).ToList() is [var side])
                        Shut(member, AmtSides.Only(side), till);
            });
        }
    }

    private void Shut(SimCharacter member, AmtSides more, float till)
    {
        foreach (var side in AmtSideExtensions.All.Where(more.Shuts)) boss?.CastFromHelper(ActionId.FirstMaleficInfluence + (uint)side, member);
        TakesHold(member, more, till);
    }

    private void TakesHold(SimCharacter member, AmtSides more, float till) => world.Events.Add(ASideShutsAfter, () =>
    {
        if (!member.IsAlive()) return;
        var shut = AmtSides.Of(member);
        if (shut.Shut > 0) member.RemoveStatus(shut.StatusId);
        member.AddStatus(shut.And(more).StatusId, till - clock.Now);
    });

    // -- What a hit shows of the side it came from --

    private const float ShowsTheSideOnceIn = 0.45f;
    private readonly Dictionary<SimCharacter, float> sidesShown = [];

    // One sign for all that land together.
    private void ShowTheSides(ActionResolved resolved)
    {
        if (AmtSwordmasterActions.ComesFrom(resolved.Action, resolved.Origin) is not { } side) return;
        foreach (var hit in resolved.Hits)
        {
            if (resolved.Action.ActionId == ActionId.LargeWillOfTheUnderworld && AmtSwordmasterActions.IsInARocksShadow(hit, resolved.Origin, resolved.NpcHits)) continue;
            var shows = clock.Now + resolved.Action.Timing.ImpactDelay;
            var isShut = AmtSides.Of(hit).Shuts(side);
            if (!isShut && sidesShown.TryGetValue(hit, out var last) && shows - last < ShowsTheSideOnceIn) continue;
            sidesShown[hit] = shows;
            world.Events.Add(resolved.Action.Timing.ImpactDelay, () =>
            {
                if (hit.IsAlive()) hit.AttachLockonVfx(isShut ? LockonId.BadSide : LockonId.GoodSide);
            });
        }
    }

    // -- His cones --

    private void Lash(float at, AmtAxis axis) => clock.Add(at, () => ConesFromHim(AmtSwordmasterActions.LashOfLight, axis.Sides()));

    private void ConesFromHim(EnemyAction cone, IEnumerable<AmtSide> ways)
    {
        if (boss is null) return;
        foreach (var side in ways) boss.CastFromHelper(cone, at: new Placement(boss.Position, side.Across().Inward()));
    }

    private void MaleficAlignment(float at, float shuts)
    {
        Bar(at, ActionId.MaleficAlignmentBar);
        clock.Add(at, () => ConesFromHim(AmtSwordmasterActions.MaleficAlignment, AmtSideExtensions.All));
        clock.Add(shuts, () =>
        {
            foreach (var member in TheLiving) Shut(member, AmtSides.All.Without(AmtSides.Of(member)), ThirdSidesHold);
        });
    }

    // -- Malefic Portent --

    private const float PassedWithin = 0.5f;

    // One on whoever has a line, which its partner has to take.
    private void FirstPortent(float tethers, float bar, float hit)
    {
        Bar(bar, ActionId.MaleficPortentBar);
        clock.Add(tethers, () =>
        {
            state.Portents.Clear();
            foreach (var line in state.FirstLines)
                if (world.Party.Living(line.On) is { } first && boss is not null)
                    state.Portents.Add((line, world.Tether(End.Passable(first, PassedWithin, PassableEnd.MinInterceptForward), boss, TetherId.Portent(state.FirstHole[line.On]), hit - tethers + 0.1f)));
        });
        clock.Add(hit, () =>
        {
            foreach (var (line, tether) in state.Portents)
                if (tether is { IsActive: true, A: { } holder } && holder.IsAlive()) Strike(holder, state.FirstHole[line.On], FirstSidesHold);
        });
    }

    // One on each, from one of its two open sides, that nobody can take.
    private void SecondPortent(float tethers, float bar, float hit)
    {
        Bar(bar, ActionId.MaleficPortentBar);
        clock.Add(tethers, () =>
        {
            foreach (var role in world.Party.Seats.Roles)
                if (world.Party.Living(role) is { } member) world.Tether(member, boss, TetherId.Portent(Struck(role)), hit - tethers);
        });
        clock.Add(hit, () =>
        {
            foreach (var role in world.Party.Seats.Roles)
                if (world.Party.Living(role) is { } member) Strike(member, Struck(role), ThirdSidesHold);
        });

        AmtSide Struck(PartyRole role) => state.ThirdHoles[role].Sides().Single(side => side != state.KeptHole[role]);
    }

    private void Strike(SimCharacter holder, AmtSide side, float till)
    {
        boss?.CastFromHelper(AmtSwordmasterActions.Portents[side], holder);
        Shut(holder, AmtSides.Only(side), till);
    }

    // -- Unyielding Will: a sword that runs in along its lane and turns at the joint beside its player --

    // The fight's own status names what it does in a column of its sheet that the sim doesn't read.
    private static void Bind(SimCharacter member)
    {
        member.AddStatus(StatusId.Bind, AmtSwordmasterActions.BindLasts);
        member.AddStatus(SimOnlyStatus.Held, AmtSwordmasterActions.BindLasts);
    }

    // How near its lane a player has to stand for the first leg to be all there is.
    private const float ItTurnsNoMoreWithin = 1.7f;
    private const float AJointFollowsEvery = 0.1f, AJointRunsAt = 9f, ReachesTheJointAfter = 0.2f, ALineLeavesAfter = 1.5f;

    private sealed class Bent(AmtBentLine line, SimEnemy? sword, SimEnemy? joint)
    {
        public AmtBentLine Line => line;
        public SimEnemy? Sword => sword;
        public SimEnemy? Joint => joint;
        public SimTether? LastLegShows { get; set; }
        // The one that runs from the joint at the player.
        public SimEnemy? LastSword { get; set; }
    }

    // `turns`: from when a tether shows that the line has a last leg, as long as its player is off the lane.
    private void BentLines(IReadOnlyList<AmtBentLine> lines, float come, float tethers, float bar, float turns, float bind, float first, float last)
    {
        var props = new List<Bent>();
        clock.Add(come, () => props.AddRange(lines.Select(line => new Bent(line,
            SpawnProp(BNpcBaseId.LineSword, BNpcNameId.ForceOfWill, new Placement(line.AtTheWall.OnTheFloor(), line.From.Inward())),
            SpawnProp(BNpcBaseId.Joint, BNpcNameId.ForceOfWill, new Placement(Beside(line) ?? line.AtTheWall.OnTheFloor(), line.From.Inward()))))));
        clock.Add(tethers, () => props.ForEach(prop => world.Tether(prop.Sword, prop.Joint, TetherId.UnyieldingWill, first - tethers)));
        clock.Add(bar, () => props.ForEach(prop =>
        {
            if (prop.Joint is { } joint) prop.Sword?.Cast(ActionId.UnyieldingWill, joint, animationLock: 0f);
        }));
        clock.Every(AJointFollowsEvery, come + AJointFollowsEvery, bind, () => props.ForEach(prop =>
        {
            if (Beside(prop.Line) is not { } there || prop.Joint is not { } joint || world.Party.Living(prop.Line.On) is not { } target) return;
            if (joint.Position.FlatDistance(there) > 0.02f) joint.MoveTo(there, AJointRunsAt);
            if (there.FlatDistance(target.Position) <= ItTurnsNoMoreWithin) prop.LastLegShows?.Despawn();
            else if (clock.Now >= turns && prop.LastLegShows is not { IsActive: true }) prop.LastLegShows = world.Tether(joint, target, TetherId.UnyieldingWill, last - clock.Now);
        }));
        clock.Add(bind, () => props.ForEach(prop =>
        {
            if (Beside(prop.Line) is { } there) prop.Joint?.SetPosition(there);
            if (world.Party.Living(prop.Line.On) is { } target) Bind(target);
        }));
        clock.Add(first, () => props.ForEach(prop =>
        {
            if (prop.Joint is not { } joint) return;
            prop.Sword?.Cast(AmtSwordmasterActions.UnyieldingWillFirstLeg, joint.Position);
            if (HasALastLeg(prop) is { } target) prop.LastSword = SpawnProp(BNpcBaseId.LineSword, BNpcNameId.ForceOfWill, joint.Placement().Face(target.Position));
        }));
        clock.Add(first + ReachesTheJointAfter, () => props.ForEach(prop =>
        {
            if (prop.Joint is { } joint) prop.Sword?.SetPosition(joint.Position);
        }));
        clock.Add(last, () => props.ForEach(prop =>
        {
            if (HasALastLeg(prop) is { } target) prop.LastSword?.Cast(AmtSwordmasterActions.UnyieldingWillLastLeg, target);
        }));
        // UNVERIFIED: how long after.
        clock.Add(last + ALineLeavesAfter, () => props.ForEach(prop =>
        {
            prop.Sword?.FadeOut();
            prop.LastSword?.FadeOut();
            prop.Joint?.FadeOut();
        }));

        SimCharacter? HasALastLeg(Bent prop) =>
            world.Party.Living(prop.Line.On) is { } target && prop.Joint is { } joint && joint.Position.FlatDistance(target.Position) > ItTurnsNoMoreWithin ? target : null;

        Vector3? Beside(AmtBentLine line) => world.Party.Living(line.On) is { } target ? line.JointBeside(target.Position.Flat()).OnTheFloor() : null;
    }

    // -- Will of the Underworld --

    // Until they hit. Of the four that open a set the two along his first cones come first, as those have gone off.
    private const float TheFirstTwoComeAhead = 8.7f, TheNextTwoComeAhead = 6.8f, FourComeAhead = 7f;
    // UNVERIFIED.
    private const float SwordsLeaveAfter = 1.5f;

    private void SwordsWaveByWave(uint baseId, float standAt, float[] bars, IReadOnlyList<AmtWave> waves, AmtAxis firstCones, EnemyAction will)
    {
        for (var nth = 0; nth < bars.Length; nth++)
        foreach (var (from, atTheWall) in waves[nth].Swords(standAt))
        {
            var ahead = nth > 0 ? FourComeAhead : firstCones.Sides().Contains(from) ? TheFirstTwoComeAhead : TheNextTwoComeAhead;
            Sword(baseId, from, atTheWall, come: bars[nth] + will.ReleasesAfter() - ahead, bars[nth], will);
        }
    }

    private void SwordsDownTheCubbies(float come, float bar)
    {
        foreach (var (from, atTheWall) in AmtWave.DownTheCubbies.Swords(Geometry.SmallSwordsStandAt))
            Sword(BNpcBaseId.SmallSword, from, atTheWall, come, bar, AmtSwordmasterActions.WillOfTheUnderworldLong);
    }

    private void Sword(uint baseId, AmtSide from, Vector2 atTheWall, float come, float bar, EnemyAction will)
    {
        SimEnemy? sword = null;
        clock.Add(come, () => sword = SpawnProp(baseId, BNpcNameId.ForceOfWill, new Placement(atTheWall.OnTheFloor(), from.Inward())));
        clock.Add(bar, () => sword?.Cast(will));
        clock.Add(bar + will.ReleasesAfter() + SwordsLeaveAfter, () => sword?.FadeOut());
    }
}
