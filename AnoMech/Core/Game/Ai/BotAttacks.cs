using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Core.Game.Ai;

// Has the bots face the boss and play their job's rotation (JobRotations) at it, for show: only cast bars, actions and the
// model's facing go out. Nothing in the run can tell: it schedules nothing, draws from streams of its own and moves nobody,
// and Rotation, casts and locks read as without it. What the strat or the fight has a bot do comes first. After SimGym's
// BotAttacks (github.com/K1r0h/SimGym, AGPL-3.0).
public sealed class BotAttacks(SimWorld world)
{
    private const float RecastBase = 2.5f;

    // The server is done with a cast this long before its bar runs out.
    private const float SlidecastSeconds = 0.5f;
    private const float LockAfterCast = 0.1f;
    private const float LockAfterAction = 0.6f;

    // What a press comes late by: after another press, on each round, and once there is something to hit.
    private const float PressSpread = 0.08f;
    private const float RoundSpread = 0.05f;
    private const float QuickestStart = 0.1f;
    private const float StartSpread = 0.9f;

    // A weave may push the next round back by this much.
    private const float WeaveClip = 0.25f;

    private const int WeavesAfterACast = 1, WeavesAfterAnInstant = 2;

    private const float ComboLasts = 30f;
    private const float BurstLasts = 15f;
    private const float BurstsApart = 20f;

    // What comes up this close to a burst waits for it, unless it is back again soon anyway.
    private const float WaitsForABurst = 8f;
    private const float WaitsFromRecast = 30f;

    // Between the end of a walk and the first cast, or the turn to the target if the model isn't there by then.
    private const float SettlesIn = 0.2f;
    private const float TurnsAnywayAfter = 1f;
    private const float TurnsFrom = 0.1f;
    // A strat's own turn that leaves the target further round than this keeps the bot from attacking.
    private const float LooksAwayFrom = 1.4f;
    private const float KeepsTargetWithin = 3f;
    // Whoever is farther than this from every enemy has no part in it, not even for the party's sake.
    private const float InTheFight = 25f;
    private const float Standstill = 0.001f;
    private const int StepsToLookThrough = 64;

    private const uint SpellCategory = 2, WeaponskillCategory = 3, AbilityCategory = 4;

    // What a status forbids, or punishes, beyond what the sheet's own locks say. The last is only read as it runs out.
    private static readonly (ushort Status, Func<ActionRow, bool> Forbids)[] Forbidding =
    [
        (960, _ => true), (639, _ => true),                     // Pyretic
        (5, IsAbility),                                         // Amnesia
        (6, IsWeaponskill), (620, IsWeaponskill),               // Pacification
        (7, IsSpell), (499, IsSpell),                           // Silence
        (4564, Heals), (4565, IsAbility),                       // Shackled Healing and Abilities
    ];
    private static readonly ushort[] Invincible = [671, 775];
    private const ushort AccelerationBomb = 5546;
    private const float StillBeforeTheBomb = 2f;

    private sealed class Bot(SimPartyNpc member, JobRotation rotation, Rng rng)
    {
        public SimPartyNpc Member => member;
        public JobRotation Rotation => rotation;
        public Rng Rng => rng;

        public RotationStep[] String = rotation.Opener;
        public bool Bursting = true;
        public int Step;
        public int NextLoop, NextBurst;
        public float BurstAt = float.NegativeInfinity;
        public readonly Queue<uint> Weaves = new();
        public int WeavesLeft;
        public int Fillers;

        public float FreeAt, RoundAt;
        public float LastRound = float.NegativeInfinity;
        public (RotationStep Step, uint Action, SimEnemy Foe, float DoneAt)? Cast;
        public SimEnemy? Foe;
        public bool Resting = true;
        public Vector3 StoodAt = member.Position;
        public float StandsSince;
        public (int Spells, float Until) Hastened;

        public readonly Dictionary<uint, float> ReadyAt = new();
        public readonly Dictionary<uint, float> UsedAt = new();
        public readonly Dictionary<uint, (int Uses, float Until)> Granted = new();

        // Since when the gauge has been filling from none, had nothing been spent past what it holds.
        public readonly Dictionary<ActionPrice, float> FillsSince = new();
        public Action<float>? TakenOver;
        public bool Broken;
    }

    private readonly Bot?[] bots = new Bot?[8];
    private readonly Dictionary<uint, ActionRow?> rows = new();
    private byte level;
    private bool plays;
    private float clock, silentUntil;

    // Who leaves whom alone: a debuff that keeps a member from hurting that enemy. For the run it is set in.
    public Func<SimPartyNpc, SimEnemy, bool>? Spares { get; set; }

    // What the party has to kill: whoever reaches it hits it before anything else. For the run it is set in.
    public Func<SimEnemy, bool>? First { get; set; }

    // Nobody attacks for that long: what is coming punishes every action.
    public void HoldFire(float seconds) => silentUntil = MathF.Max(silentUntil, clock + seconds);

    internal void Start()
    {
        Stop();
        level = PartyCreator.Level(world);
        plays = true;
    }

    internal void Stop()
    {
        for (var i = 0; i < bots.Length; i++) Release(i);
        plays = false;
        Spares = null;
        First = null;
        clock = silentUntil = 0f;
    }

    internal void Tick(float deltaSeconds)
    {
        if (!plays) return;
        clock += deltaSeconds;
        for (var i = 0; i < bots.Length; i++)
        {
            var member = Plugin.Config.BotRotations ? world.Party.Get(i) as SimPartyNpc : null;
            if (!ReferenceEquals(bots[i]?.Member, member))
            {
                Release(i);
                bots[i] = member is null ? null : Seat(member, i);
            }
            if (bots[i] is not { Broken: false } bot) continue;
            try
            {
                Play(bot);
            }
            catch (Exception e)
            {
                bot.Broken = true;
                DiagnosticLog.Warn($"[BotAttacks] {bot.Member.Role} stops attacking for this run: {e}");
            }
        }
    }

    private Bot? Seat(SimPartyNpc member, int slot)
    {
        if (JobRotations.Of(member.ClassJob, level) is not { } rotation) return null;
        var bot = new Bot(member, rotation, world.Stream($"bot-attacks-{slot}"));
        foreach (var price in JobRotations.Prices.Values) bot.FillsSince[price] = clock;
        bot.TakenOver = seconds =>
        {
            bot.Cast = null;
            bot.Weaves.Clear();
            bot.FreeAt = MathF.Max(bot.FreeAt, clock + MathF.Max(seconds, LockAfterAction));
        };
        member.Casting.TakenOver += bot.TakenOver;
        return bot;
    }

    private void Release(int slot)
    {
        if (bots[slot] is not { } bot) return;
        Drop(bot);
        bot.Member.Casting.TakenOver -= bot.TakenOver;
        bots[slot] = null;
    }

    private static void Drop(Bot bot)
    {
        if (bot.Cast is null) return;
        bot.Cast = null;
        bot.Member.Casting.DropShown();
    }

    // ── One frame of one bot ────────────────────────────────────────────

    private void Play(Bot bot)
    {
        var member = bot.Member;
        // The walk a strat has just ordered starts on this very frame.
        var walks = member.IsSentElsewhere || Vector3.DistanceSquared(member.Position, bot.StoodAt) > Standstill * Standstill;
        bot.StoodAt = member.Position;
        if (walks) bot.StandsSince = clock;

        var foe = bot.Foe = member.FreeToAttack ? Target(bot) : null;
        if (foe is not null) Face(bot, foe, walks);
        var may = foe is not null && clock >= silentUntil && !NearsTheBomb(member) && !LooksAway(member, foe);
        if (bot.Cast is { } cast)
        {
            if (!may || !ReferenceEquals(cast.Foe, foe) || walks && clock < cast.DoneAt || Forbidden(member, cast.Action))
            {
                Drop(bot);
                bot.RoundAt = clock + bot.Rng.NextSingle() * PressSpread;
            }
            else if (clock >= cast.DoneAt)
            {
                bot.Cast = null;
                Show(bot, cast.Action, foe!);
                bot.FreeAt = clock + LockAfterCast + bot.Rng.NextSingle() * PressSpread;
                Advance(bot, cast.Step, WeavesAfterACast);
            }
            return;
        }
        if (!may)
        {
            bot.Resting = true;
            bot.Weaves.Clear();
            return;
        }
        if (bot.Resting)
        {
            bot.Resting = false;
            bot.RoundAt = MathF.Max(bot.RoundAt, clock + QuickestStart + bot.Rng.NextSingle() * StartSpread);
        }
        if (clock < bot.FreeAt || Weave(bot, foe!, walks) || clock < bot.RoundAt) return;
        PickUp(bot);
        PressNext(bot, foe!, walks);
    }

    // As the game turns whoever attacks, but for one its strat has turned some way of its own.
    private void Face(Bot bot, SimEnemy foe, bool walks)
    {
        var member = bot.Member;
        if (walks || member.Aimed || clock < bot.StandsSince + (member.HasArrived ? SettlesIn : TurnsAnywayAfter)) return;
        if (MathF.Abs(Off(member.ShownRotation, member, foe)) > TurnsFrom) member.LookAt(foe);
    }

    private static bool LooksAway(SimPartyNpc member, SimEnemy foe) => member.Aimed && MathF.Abs(Off(member.Rotation, member, foe)) > LooksAwayFrom;

    private static float Off(float rotation, SimPartyNpc member, SimEnemy foe)
    {
        var way = foe.Position - member.Position;
        return way.X * way.X + way.Z * way.Z < 0.01f ? 0f : MathUtil.NormalizeRotation(MathF.Atan2(way.X, way.Z) - rotation);
    }

    private static bool NearsTheBomb(SimPartyNpc member)
        => member.FindStatus(AccelerationBomb) is { RemainingTime: < StillBeforeTheBomb };

    private void PressNext(Bot bot, SimEnemy foe, bool walks)
    {
        if (NextStep(bot) is not var (step, action)) return;
        if (Forbidden(bot.Member, action)) return;
        if (Reaches(bot, action, foe))
        {
            var seconds = CastSeconds(bot, step, action);
            var hastened = seconds > 0f && bot.Hastened.Spells > 0 && clock <= bot.Hastened.Until;
            if (seconds <= 0f || hastened)
            {
                if (hastened) bot.Hastened.Spells--;
                StartRound(bot);
                Use(bot, action, foe);
                Advance(bot, step, WeavesAfterAnInstant);
                return;
            }
            if (!walks)
            {
                if (clock < bot.StandsSince + SettlesIn) return;
                bot.Cast = (step, action, foe, clock + seconds - SlidecastSeconds);
                StartRound(bot);
                bot.Member.Casting.ShowCast(action, seconds, Facing(bot, action, foe), AimedAt(bot, Row(action)!, foe).GameObjectId);
                return;
            }
            if (bot.Rotation.Hastener is not 0 and var hastener && !Forbidden(bot.Member, hastener) && Recharged(bot, hastener))
            {
                Use(bot, hastener, foe);
                return;
            }
        }
        Fill(bot, foe);
    }

    // The step can't be had: out of reach, or a cast on the walk.
    private void Fill(Bot bot, SimEnemy foe)
    {
        while (bot.Fillers < bot.Rotation.OnTheMove.Length)
        {
            var filler = bot.Rotation.OnTheMove[bot.Fillers++];
            if (!Due(bot, filler) || !Fits(filler)) continue;
            Press(filler);
            return;
        }
        if (bot.Rotation.Fallback is not 0 and var fallback && Fits(fallback)) Press(fallback);

        bool Fits(uint action) => Reaches(bot, action, foe) && !Forbidden(bot.Member, action);

        void Press(uint action)
        {
            StartRound(bot);
            Use(bot, action, foe);
        }
    }

    // True once something went out.
    private bool Weave(Bot bot, SimEnemy foe, bool walks)
    {
        if (bot.WeavesLeft == 0 || clock + LockAfterAction > bot.RoundAt + WeaveClip) return false;
        while (bot.Weaves.TryDequeue(out var weave))
            if (Goes(weave)) return true;
        if (ReferenceEquals(bot.String, bot.Rotation.Opener)) return false;
        foreach (var weave in bot.Rotation.AsReady)
            if (!Waits(bot, weave) && Goes(weave)) return true;
        return false;

        bool Goes(uint weave)
        {
            if (JobRotations.Leaps(weave) && (walks || bot.Member.MovementLocked) || !Granted(bot, weave) || !Reaches(bot, weave, foe) || Forbidden(bot.Member, weave) || !Recharged(bot, weave)) return false;
            bot.WeavesLeft--;
            Use(bot, weave, foe);
            return true;
        }
    }

    private bool Waits(Bot bot, uint weave)
        => bot.Rotation.BurstOn is not 0 and var burstOn && bot.ReadyAt.GetValueOrDefault(burstOn) <= clock + WaitsForABurst && Row(weave)!.RecastSeconds >= WaitsFromRecast;

    // ── The rotation ────────────────────────────────────────────────────

    // After a break: a string from its start again, or the next one if what the burst was for has run out.
    private void PickUp(Bot bot)
    {
        var away = clock - bot.LastRound;
        if (away <= ComboLasts && !(bot.Bursting && away > BurstLasts)) return;
        bot.Step = bot.Bursting && bot.ReadyAt.GetValueOrDefault(bot.Rotation.BurstOn) > clock ? bot.String.Length : 0;
    }

    private (RotationStep Step, uint Action)? NextStep(Bot bot)
    {
        for (var looked = 0; looked < StepsToLookThrough; looked++)
        {
            if (bot.Step >= bot.String.Length)
            {
                bot.Step = 0;
                bot.String = NextString(bot);
                if (bot.String.Length == 0) return null;
            }
            var step = bot.String[bot.Step];
            var action = Granted(bot, step.Action) && Due(bot, step.Action) ? step.Action : step.Otherwise;
            // A heal that hurts the others is left out; anything else forbidden is waited for.
            if (action != 0 && !(Row(action) is { } row && Heals(row) && Forbidden(bot.Member, action))) return (step, action);
            bot.Step++;
        }
        return null;
    }

    private RotationStep[] NextString(Bot bot)
    {
        var rotation = bot.Rotation;
        bot.Bursting = false;
        if (rotation.Bursts.Length > 0)
        {
            var burst = rotation.Bursts[bot.NextBurst % rotation.Bursts.Length];
            var before = Math.Max(0, Array.FindIndex(burst, step => step.Weaves.Contains(rotation.BurstOn)));
            if (clock >= bot.BurstAt + BurstsApart && bot.ReadyAt.GetValueOrDefault(rotation.BurstOn) <= clock + before * rotation.Gcd)
            {
                bot.NextBurst++;
                bot.NextLoop = 0;
                bot.BurstAt = clock;
                bot.Bursting = true;
                return burst;
            }
        }
        return rotation.Loop.Length == 0 ? [] : rotation.Loop[bot.NextLoop++ % rotation.Loop.Length];
    }

    private void StartRound(Bot bot)
    {
        bot.LastRound = clock;
        bot.RoundAt = clock + bot.Rotation.Gcd + bot.Rng.NextSingle() * RoundSpread;
    }

    private static void Advance(Bot bot, RotationStep step, int weaves)
    {
        bot.WeavesLeft = weaves;
        bot.Step++;
        bot.Fillers = 0;
        bot.Weaves.Clear();
        foreach (var weave in step.Weaves) bot.Weaves.Enqueue(weave);
    }

    private void Use(Bot bot, uint action, SimEnemy foe)
    {
        Show(bot, action, foe);
        bot.FreeAt = clock + LockAfterAction + bot.Rng.NextSingle() * PressSpread;
    }

    private void Show(Bot bot, uint action, SimEnemy foe)
    {
        var row = Row(action)!;
        bot.Member.Casting.ShowAction(action, Facing(bot, action, foe), AimedAt(bot, row, foe).GameObjectId, Strikes(row) ? foe.GameObjectId : bot.Member.GameObjectId);
        if (bot.Granted.TryGetValue(action, out var left)) bot.Granted[action] = left with { Uses = left.Uses - 1 };
        foreach (var (granted, grant) in JobRotations.Grants)
            if (grant.By.Contains(action)) bot.Granted[granted] = (grant.Uses, clock + grant.Lasts);
        if (JobRotations.Prices.TryGetValue(action, out var price))
            bot.FillsSince[price] = MathF.Max(bot.FillsSince[price], clock - price.Every * price.Holds) + price.Every;
        if (JobRotations.Pays.TryGetValue(action, out var paid)) bot.FillsSince[paid] -= paid.Every;
        bot.UsedAt[action] = clock;
        if (action == bot.Rotation.Hastener) bot.Hastened = (JobRotations.HastenedSpells, clock + JobRotations.HastenedSeconds);
    }

    // Whoever attacks while they stand turns to the target with it.
    private float Facing(Bot bot, uint action, SimEnemy foe)
    {
        var member = bot.Member;
        return member.Aimed || member.IsSentElsewhere || Row(action)!.CanTargetSelf ? member.ShownRotation : member.ShownRotation + Off(member.ShownRotation, member, foe);
    }

    private bool Granted(Bot bot, uint action)
        => !JobRotations.Grants.ContainsKey(action) || bot.Granted.TryGetValue(action, out var left) && left.Uses > 0 && clock <= left.Until;

    private bool Due(Bot bot, uint action)
        => (!JobRotations.Apart.TryGetValue(action, out var apart) || clock >= bot.UsedAt.GetValueOrDefault(action, float.NegativeInfinity) + apart)
           && (!JobRotations.Prices.TryGetValue(action, out var price) || clock >= bot.FillsSince[price] + price.Every);

    // Spends a charge.
    private bool Recharged(Bot bot, uint action)
    {
        if (Row(action) is not { } row) return false;
        var ready = MathF.Max(clock, bot.ReadyAt.GetValueOrDefault(action));
        if (ready - clock > row.RecastSeconds * (JobRotations.Charges(action, level) - 1)) return false;
        bot.ReadyAt[action] = ready + row.RecastSeconds;
        return true;
    }

    private float CastSeconds(Bot bot, RotationStep step, uint action)
        => (action == step.Action ? step.CastSeconds : null) ?? Row(action)?.CastSeconds ?? 0f;

    // ── Whom, and with what ─────────────────────────────────────────────

    private static SimCharacter AimedAt(Bot bot, ActionRow row, SimEnemy foe) => row.CanTargetSelf ? bot.Member : foe;

    // At a target or, unlike what only helps its user or the party, all around its user.
    private static bool Strikes(ActionRow row) => !row.CanTargetSelf || row.AttackType < 0;

    private static bool IsSpell(ActionRow row) => row.ActionCategory == SpellCategory;
    private static bool IsWeaponskill(ActionRow row) => row.ActionCategory == WeaponskillCategory;
    private static bool IsAbility(ActionRow row) => row.ActionCategory == AbilityCategory;
    private static bool Heals(ActionRow row) => IsSpell(row) && row.CanTargetSelf;

    private bool Forbidden(SimPartyNpc member, uint action)
    {
        foreach (var (status, forbids) in Forbidding)
            if (member.HasStatus(status) && Row(action) is { } row && forbids(row)) return true;
        return false;
    }

    private bool Reaches(Bot bot, uint action, SimEnemy foe)
    {
        if (Row(action) is not { } row) return false;
        var range = !Strikes(row) ? InTheFight : row.CanTargetSelf ? row.EffectRange : row.Range < 0 ? bot.Rotation.Reach : row.Range;
        return Gap(bot.Member, foe) <= range;
    }

    private static float Gap(SimPartyNpc member, SimEnemy foe) => member.Position.FlatDistance(foe.Position) - foe.HitboxRadius - member.HitboxRadius;

    // The one it is on for as long as it has it, or another isn't much nearer.
    private SimEnemy? Target(Bot bot)
    {
        var member = bot.Member;
        SimEnemy? nearest = null, first = null;
        foreach (var child in world.Children)
        {
            if (child is not SimEnemy enemy || !CanBeHit(member, enemy)) continue;
            var away = Gap(member, enemy);
            if (nearest is null || away < Gap(member, nearest)) nearest = enemy;
            if (away <= bot.Rotation.Reach && First?.Invoke(enemy) == true && (first is null || away < Gap(member, first))) first = enemy;
        }
        if (first is not null) return first;
        if (nearest is null || bot.Foe is not { } current || !CanBeHit(member, current)) return nearest;
        var gap = Gap(member, current);
        return gap <= bot.Rotation.Reach || gap <= Gap(member, nearest) + KeepsTargetWithin ? current : nearest;
    }

    // The client can't deliver an action to an actor it doesn't have.
    private bool CanBeHit(SimPartyNpc member, SimEnemy enemy)
        => enemy is { Targetable: true, IsActive: true, Dead: false, PacketSpawnPending: false, SpawnConfig.IsHostile: true, Proxy.Exists: true }
           && Natives.BattleCharas.IsInCharacterManager(enemy.GameObjectId.ObjectId) && !Invincible.Any(enemy.HasStatus) && Spares?.Invoke(member, enemy) != true;

    private ActionRow? Row(uint action)
    {
        if (!rows.TryGetValue(action, out var row)) rows[action] = row = Natives.Data.Action(action);
        return row;
    }
}
