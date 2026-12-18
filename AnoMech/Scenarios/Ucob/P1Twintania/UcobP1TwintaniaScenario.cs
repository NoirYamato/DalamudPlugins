using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

// UCoB P1, Twintania, from the pull to her third neurolink. No health is played, so the phase runs on the game's clock
// for a party that pushes no threshold early: neurolinks at 26.93 s, then 44.87 s and 68.51 s after the one before. No
// enmity is played either: her target is the main tank's seat until a Provoke gives it to another.
//
// From the pull: Plummet on her target, a twister under four players, a Fireball five share and Death Sentence; she is
// dragged to the first neurolink. Then Liquid Hell twice on whoever stands farthest, a hatch each Generate, Death
// Sentence and twisters; the second neurolink. Then Liquid Hell, two hatches each Generate, a Fireball everyone but the
// tanks share while Liquid Hell chases one player, Death Sentence, two Plummets, twisters and Liquid Hell again; the
// third neurolink.
public sealed class UcobP1TwintaniaScenario : IScenario, IStartsFromAPart
{
    public const float Neurolink1 = 26.93f;
    public const float Neurolink2 = Neurolink1 + 44.87f;
    public const float Neurolink3 = Neurolink2 + 68.51f;
    public const float SheTurnsUntargetable = Neurolink2 + 67.57f;
    public const float SheLeaves = Neurolink3 + 1.0f;

    // Her first swing 3.38 s after the pull, then one each 3.04 s she isn't casting, within the sheet's range 5 past
    // both hitboxes.
    private const float FirstSwing = 3.38f;
    private const float AutoAttackEvery = 3.04f;
    private const float AutoAttackReachPastHerHitbox = 5f;
    private const float HerNeurolinkAt = 2.92f;
    // Her armour breaks this long before each neurolink drops.
    private const float ArmourBreaksBeforeANeurolink = 0.83f;
    private const float FirstDeathSentence = 19.92f;
    private const float SecondDeathSentence = Neurolink1 + 28.64f;
    private const float SecondGenerate = Neurolink1 + 36.55f;

    // Where the strat's tanks leave her: at the first and second neurolinks, and once the second's drag is done (its
    // runs, every seed within 0.2 y). A later start finds her and her neurolinks there.
    private static readonly Vector3[] WhereTheDragsLeaveHer = [new(-7.41f, 0f, -4.29f), new(7.39f, 0f, -4.58f), new(0.3f, 0f, 9.3f)];

    // The second Generate's oviform reaches its player in the first neurolink this long after the Generate, as the
    // strat walks it there (its runs, every seed).
    private const float SecondHatchLandsAfter = 6.9f;

    // A twister drops this long after its bar starts.
    public const float TwistersDropAfter = 1.93f;
    public const float LiquidHellApart = 1.16f;

    public string Name => "Twintania";
    public IPhase Phase => UcobZone.P1;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly UcobP1TwintaniaSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UcobP1TwintaniaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private UcobP1TwintaniaState state = null!;
    private SimEnemy? twintania;
    private UcobTwisters twisters = new();
    private UcobHatches hatches = new();
    private UcobNeurolinks neurolinks = new();
    private UcobLiquidHell liquidHell = new();
    private PhaseClock clock = null!;

    internal UcobP1TwintaniaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP1TwintaniaState(world.Rng, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        twisters = new UcobTwisters();
        hatches = new UcobHatches();
        neurolinks = state.Neurolinks;
        liquidHell = state.LiquidHell;
        SpawnTwintania();
        state.Twintania = twintania;
        if (state.StartsWith != UcobP1TwintaniaPart.Pull) world.Events.Add(0f, PickUpMidPhase);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobP1TwintaniaState>)AiStrats[idx]).Run(state, world);

        // From the pull.
        clock.Add(0.5f, SheTakesTheMainTank);
        clock.Add(HerNeurolinkAt, () => twintania?.AddStatus(StatusId.TwintaniaNeurolink));
        clock.Add(6.50f, () => AtHerTarget(Actions.Plummet));
        clock.Add(10.56f, () => Mark(state.FirstFireball, LockonId.Fireball));
        Twisters(10.63f, state.Twisters[0]);
        clock.Add(15.81f, () => FireballOn(Actions.FireballForFive, state.FirstFireball));
        clock.Add(FirstDeathSentence, () => AtHerTarget(Actions.DeathSentence));
        clock.Add(Neurolink1 - ArmourBreaksBeforeANeurolink, () => twintania?.PlayActionTimeline(TimelineId.ArmourBreaks));
        clock.Add(Neurolink1, LeaveANeurolink);

        // From the first neurolink.
        LiquidHells(Neurolink1 + 8.57f, Farthest);
        clock.Add(Neurolink1 + 14.14f, () => Generate(state.Hatches[0]));
        LiquidHells(Neurolink1 + 20.79f, Farthest);
        clock.Add(SecondDeathSentence, () => AtHerTarget(Actions.DeathSentence));
        clock.Add(SecondGenerate, () => Generate(state.Hatches[1]));
        Twisters(Neurolink1 + 40.94f, state.Twisters[1]);
        clock.Add(Neurolink2 - ArmourBreaksBeforeANeurolink, () => twintania?.PlayActionTimeline(TimelineId.ArmourBreaks));
        clock.Add(Neurolink2, LeaveANeurolink);

        // From the second.
        LiquidHells(Neurolink2 + 8.58f, Farthest);
        clock.Add(Neurolink2 + 14.13f, () => Generate(state.Hatches[2]));
        clock.Add(Neurolink2 + 20.54f, () => Mark(state.LateFireball, LockonId.Fireball));
        LiquidHells(Neurolink2 + 20.75f, () => world.Party.Get(state.TargetedLiquidHell) is { } target && target.IsAlive() ? target : null);
        clock.Add(Neurolink2 + 27.73f, () => FireballOn(Actions.FireballForSix, state.LateFireball));
        clock.Add(Neurolink2 + 32.86f, () => AtHerTarget(Actions.DeathSentence));
        clock.Add(Neurolink2 + 40.01f, () => AtHerTarget(Actions.Plummet));
        clock.Add(Neurolink2 + 43.85f, () => Generate(state.Hatches[3]));
        Twisters(Neurolink2 + 48.24f, state.Twisters[2]);
        clock.Add(Neurolink2 + 55.41f, () => AtHerTarget(Actions.Plummet));
        LiquidHells(Neurolink2 + 57.71f, Farthest);
        clock.Add(Neurolink2 + 63.41f, () => Generate(state.Hatches[4]));
        clock.Add(SheTurnsUntargetable, SheGoesUntargetable);
        clock.Add(Neurolink3 - ArmourBreaksBeforeANeurolink, () => twintania?.PlayActionTimeline(TimelineId.ArmourBreaks));
        clock.Add(Neurolink3, LeaveANeurolink);
        clock.Add(SheLeaves, () => Warps.OutAndAway(world, twintania, ActionTimelineId.WarpStart2));

        for (var swing = FirstSwing; swing < SheTurnsUntargetable; swing += AutoAttackEvery) clock.Add(swing, SwingAtHerTarget);
    }

    public void Tick(float delta, float elapsed)
    {
        neurolinks.Tick(world);
        liquidHell.Tick(world);
        twisters.Tick(world, twintania);
        hatches.Tick(world);
    }

    // A later start finds her where the tanks dragged her, facing the way the drag left her.
    private void SpawnTwintania()
    {
        var at = state.StartsWith switch
        {
            UcobP1TwintaniaPart.FirstNeurolink => new Placement(WhereTheDragsLeaveHer[0], MathF.PI),
            UcobP1TwintaniaPart.SecondNeurolink => new Placement(WhereTheDragsLeaveHer[2], -0.55f),
            _ => new Placement(Geometry.TwintaniaBeforeThePull, 0f),
        };
        twintania = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Twintania,
            NameId: BNpcNameId.Twintania,
            Level: UcobConstants.Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: at));
        twintania?.SetProvokable(true);
    }

    // A later start sets up what the phase so far leaves: her Neurolink and her hold on the main tank, the last Death
    // Sentence's vulnerability on the tank it hit, and from the second neurolink on, both neurolinks and the Mana
    // Hypersensitivity of the second Generate's player.
    private void PickUpMidPhase()
    {
        twintania?.AddStatus(StatusId.TwintaniaNeurolink);
        SheTakesTheMainTank();
        var second = state.StartsWith == UcobP1TwintaniaPart.SecondNeurolink;
        Carry(second ? PartyRole.OffTank : PartyRole.MainTank, StatusId.SlashingResistanceDownII,
            (second ? SecondDeathSentence : FirstDeathSentence) + Actions.DeathSentence.ReleasesAfter(),
            Actions.DeathSentenceVulnerability);
        if (!second) return;
        neurolinks.Spawn(world, WhereTheDragsLeaveHer[0]);
        neurolinks.Spawn(world, WhereTheDragsLeaveHer[1]);
        foreach (var hatched in state.Hatches[1])
            Carry(hatched, StatusId.ManaHypersensitivity, SecondGenerate + SecondHatchLandsAfter, Actions.ManaHypersensitivity);
    }

    // A status that came at `cameAt` on the phase's clock, for what is left of it.
    private void Carry(PartyRole seat, ushort statusId, float cameAt, float lasts)
    {
        var left = cameAt + lasts - clock.Now;
        if (left > 0f && world.Party.Get(seat) is { } member && member.IsAlive()) member.AddStatus(statusId, left);
    }

    private void SheTakesTheMainTank()
    {
        if (twintania is { } her && LivingOrNext(PartyRole.MainTank) is { } tank)
            her.SetTarget(tank, follow: true, speed: Geometry.TwintaniaSpeed);
    }

    private void SheGoesUntargetable()
    {
        hatches.FadeAll();
        if (twintania is not { } her) return;
        her.SetTargetable(false);
        her.RemoveStatus(StatusId.TwintaniaNeurolink);
        her.StopMoving();
        her.SetTarget(null);
    }

    private void LeaveANeurolink()
    {
        if (twintania is { } her) neurolinks.Spawn(world, her.Position);
    }

    private void SwingAtHerTarget()
    {
        if (twintania is not { Targetable: true } her || !her.IsAlive() || her.AnimationLock) return;
        if (her.Target is not { } target || !target.IsAlive()) return;
        if (Distance(her.Position, target.Position) > her.HitboxRadius + target.HitboxRadius + AutoAttackReachPastHerHitbox) return;
        her.Cast(Actions.TwintaniaAutoAttack, target);
    }

    private void AtHerTarget(EnemyAction action)
    {
        if (twintania is not { } her || !her.IsAlive()) return;
        var target = her.Target is { } aimed && aimed.IsAlive() ? aimed : LivingOrNext(PartyRole.MainTank);
        if (target is not null) her.Cast(action, target);
    }

    private void Mark(PartyRole seat, uint lockonId) => LivingOrNext(seat)?.AttachLockonVfx(lockonId);

    private void FireballOn(EnemyAction action, PartyRole seat)
    {
        if (twintania is { } her && her.IsAlive() && LivingOrNext(seat) is { } target) her.Cast(action, target);
    }

    // The bar, then the twisters under the four players as they stand; times on the phase's clock, as below.
    private void Twisters(float castAt, IReadOnlyList<PartyRole> under)
    {
        clock.Add(castAt, () => twintania?.Cast(Actions.Twister));
        clock.Add(castAt + TwistersDropAfter,
            () => twisters.Drop(world, under.Select(world.Party.Get).OfType<SimCharacter>()));
    }

    // Five drops 1.16 s apart, each on whoever `target` names as it lands.
    private void LiquidHells(float firstAt, System.Func<SimCharacter?> target)
    {
        for (var drop = 0; drop < 5; drop++)
            clock.Add(firstAt + drop * LiquidHellApart, () =>
            {
                if (twintania is { } her && her.IsAlive() && target() is { } on) liquidHell.Drop(world, her, on);
            });
    }

    private SimCharacter? Farthest()
    {
        if (twintania is not { } her) return null;
        return world.Party.ActiveMembers().Where(member => member.IsAlive()).MaxBy(member => Distance(member.Position, her.Position));
    }

    private void Generate(IReadOnlyList<PartyRole> marked)
    {
        if (twintania is not { } her || !her.IsAlive() || !her.Targetable) return;
        hatches.Generate(world, her, marked.Select(world.Party.Get).OfType<SimCharacter>().ToList());
    }

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    private static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
