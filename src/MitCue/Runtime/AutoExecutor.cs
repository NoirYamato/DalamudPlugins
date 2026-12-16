using MitCue.Core;
using MitCue.Core.Actions;
using MitCue.Core.Plans;
using MitCue.Core.Reminders;
using MitCue.Util;

namespace MitCue.Runtime;

/// <summary>Whom or where an automatic use aims (<see cref="AutoTargets.For"/>).</summary>
internal enum AutoTarget
{
    /// <summary>Nobody MitCue can tell ("R1", "your 3rd-in-line player"): the call is left to the player.</summary>
    None,

    /// <summary>The player (self-only and party-wide actions).</summary>
    Self,

    /// <summary>What pressing the button would do: the player's target when it is in the party, else the player.</summary>
    FriendlyOrSelf,

    /// <summary>The player's target when it is in the party (the player included), else nobody: the call stays the player's.</summary>
    PartyTarget,

    /// <summary>
    /// The tank the enemies are attacking ("MT", "Tank", "the Bladedance tank"); nobody while enemies attack both tanks
    /// (two bosses, or an add on the other tank), when MitCue cannot tell which tank is meant.
    /// </summary>
    MainTank,

    /// <summary>
    /// The other tank ("OT", "Co-Tank"): for a tank, the co-tank; for anyone else, the tank the enemies are not attacking
    /// (nobody when <see cref="MainTank"/> is nobody).
    /// </summary>
    OffTank,

    /// <summary>
    /// The player's enemy target, else the boss (Feint, Addle). An enemy debuff the game only takes on the player
    /// (Reprisal, centred on them) goes on the player: <see cref="AutoExecutor"/> tries <see cref="Self"/> next.
    /// </summary>
    Enemy,

    /// <summary>A placed area (Asylum, Sacred Soil, Liturgy of the Bell, Earthly Star): at the player's feet.</summary>
    Ground,
}

/// <summary>What the game side does for <see cref="AutoExecutor"/> (ActionManager, object table, party list).</summary>
internal interface IActionInvoker
{
    /// <summary>
    /// True when the player could press something now: alive, not casting, not mounted, in no cutscene, with no animation
    /// lock and no action queued (so an automatic use never replaces one the player queued), and not channelling Passage
    /// of Arms (any action would end it).
    /// </summary>
    bool CanActNow { get; }

    /// <summary>Seconds until the global cooldown is ready (0 when it is).</summary>
    double GcdRemaining { get; }

    /// <summary>The game object id <paramref name="target"/> stands for now, or null when nobody fits.</summary>
    ulong? Resolve(AutoTarget target);

    /// <summary>The action the button of <paramref name="actionId"/> fires now (upgrades, transformed buttons).</summary>
    uint Adjust(uint actionId);

    /// <summary>True when the game would accept <paramref name="actionId"/> on that target now (recast, resources, range, status).</summary>
    bool CanUse(uint actionId, AutoTarget target, ulong targetId);

    /// <summary>Uses the action (a placed area at the player's feet); true when the game took it.</summary>
    bool Use(uint actionId, AutoTarget target, ulong targetId);
}

/// <summary>One automatic use, for the Debug tab.</summary>
/// <param name="Clock">Monotonic clock of the use.</param>
/// <param name="TimelineTime">Timeline time of the use.</param>
/// <param name="ActionId">The action fired (after <see cref="IActionInvoker.Adjust"/>).</param>
/// <param name="Name">Its name, from the action catalog.</param>
/// <param name="Target">Whom it aimed at.</param>
/// <param name="Accepted">True when the game took it.</param>
internal sealed record AutoUse(double Clock, double TimelineTime, uint ActionId, string Name, AutoTarget Target, bool Accepted);

/// <summary>Reads a call's target ("Tank", "OT", "Co-Tank", "R1") for an automatic use.</summary>
internal static class AutoTargets
{
    /// <summary>Deployment Tactics: an Adloquium it spreads goes on the Scholar or their party target.</summary>
    public const uint DeploymentTactics = 3585;

    private static readonly char[] Separators = [' ', '-', '/', ',', '.', '(', ')', '&', '+', '\'', '"', ':', ';', '!', '?'];

    /// <summary>
    /// Where an automatic use of an action aimed at <paramref name="kind"/> goes, for an entry whose target reads
    /// <paramref name="text"/>. Only single-target actions read the text: self-only and party-wide actions go on the player,
    /// placed areas at the player's feet, enemy debuffs on the enemy.
    /// </summary>
    public static AutoTarget For(ActionTarget kind, string? text) => kind switch
    {
        ActionTarget.Self or ActionTarget.Party => AutoTarget.Self,
        ActionTarget.Ground => AutoTarget.Ground,
        ActionTarget.Enemy => AutoTarget.Enemy,
        ActionTarget.Single => ForSingle(text),
        _ => AutoTarget.None,
    };

    /// <summary>
    /// Where an automatic use of <paramref name="kind"/> goes for <paramref name="entry"/>, played by <paramref name="job"/>:
    /// <see cref="For"/> with the entry's target, except for a single-target action of a call that names no one. That goes
    /// where the button would (<see cref="AutoTarget.FriendlyOrSelf"/>) for a tank (its own mitigation: The Blackest
    /// Night, Heart of Corundum) and for an Adloquium that Deployment Tactics spreads; any other player's single-target
    /// call that names no one (a healer's Divine Benison or Excogitation) goes only on their party target
    /// (<see cref="AutoTarget.PartyTarget"/>), never on them by default.
    /// </summary>
    public static AutoTarget ForCall(ActionTarget kind, PlanEntry entry, Job job)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (kind != ActionTarget.Single || !string.IsNullOrWhiteSpace(entry.Target))
            return For(kind, entry.Target);
        if (Jobs.RoleOf(job) == Role.Tank || entry.Do.Any(i => i != null && i.ActionIds().Contains(DeploymentTactics)))
            return AutoTarget.FriendlyOrSelf;
        return AutoTarget.PartyTarget;
    }

    /// <summary>
    /// A single-target call's target: none written, what the button would do (<see cref="AutoTarget.FriendlyOrSelf"/>);
    /// "you", "yourself" or "self", the player; "OT", "off tank", "co-tank" or "T2", <see cref="AutoTarget.OffTank"/>;
    /// "MT", "main tank", "T1" or any other text naming one tank ("Tank", "a tank", "the Solar Ray tank"),
    /// <see cref="AutoTarget.MainTank"/>. Text naming both tanks ("the tanks", "MT/OT": a shield for each) and anything
    /// else ("R1", "Range", "your 3rd/4th-in-line player") is <see cref="AutoTarget.None"/>: MitCue cannot tell who is
    /// meant, so the call stays the player's.
    /// </summary>
    public static AutoTarget ForSingle(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return AutoTarget.FriendlyOrSelf;

        var words = text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        if (words.Any(w => w is "you" or "yourself" or "self"))
            return AutoTarget.Self;

        var main = words.Any(w => w is "mt" or "t1" or "maintank") || Follows(words, "main", "tank");
        var off = words.Any(w => w is "ot" or "t2" or "offtank" or "cotank") || Follows(words, "off", "tank") || Follows(words, "co", "tank");
        if ((main && off) || words.Contains("tanks"))
            return AutoTarget.None;
        if (off)
            return AutoTarget.OffTank;
        if (main || words.Contains("tank"))
            return AutoTarget.MainTank;
        return AutoTarget.None;
    }

    private static bool Follows(string[] words, string first, string second)
    {
        for (var i = 0; i + 1 < words.Length; i++)
        {
            if (words[i] == first && words[i + 1] == second)
                return true;
        }

        return false;
    }
}

/// <summary>
/// "Automatically execute actions" (<see cref="Configuration.AutoExecute"/>): when one of the player's own calls turns
/// NOW in the live session, uses its action for them. The overlay, the sound and done/missed tracking stay as they are:
/// the use is detected like a press of the player's, so the call turns done.
/// </summary>
/// <remarks>
/// <para>
/// A call is used once it is <see cref="ReminderState.Due"/> (so never before its NOW cue, which already waits for the
/// earliest use that covers the hit), when it names an action (not a note), is not optional, and, in a sequence, the
/// steps before it are over. Of an either-or call, the first option that the game accepts is used. Only actions in
/// MitCue's action catalog that the player's job has are used, and never limit breaks, movement (Aetherial Shift, Icarus)
/// or another player's position or enmity (Rescue, Shirk, Provoke, Cover, Esuna): <see cref="MayUse"/>. A call whose
/// target MitCue cannot tell (<see cref="AutoTargets.ForCall"/> gives <see cref="AutoTarget.None"/>, or no one fits) stays
/// the player's. Nothing is used while the player channels Passage of Arms, which any action would end
/// (<see cref="IActionInvoker.CanActNow"/>).
/// </para>
/// <para>
/// No spam: at most one use every <see cref="MinInterval"/> seconds, only while the player could press something
/// (<see cref="IActionInvoker.CanActNow"/>) and the game would accept the action (<see cref="IActionInvoker.CanUse"/>),
/// one use per call (a use the game refused is tried again after <see cref="RetryAfter"/> seconds, at most
/// <see cref="MaxTries"/> times), and an off-GCD action waits while the GCD is about to come back
/// (<see cref="WeaveWindow"/>) unless its call is about to end. A button that now fires another action is used only
/// when that is the planned action's upgrade, or a form another action gave it (Adloquium as Manifestation in
/// Seraphism); never the planned action's own second press (Liturgy of the Bell's, Temperance's Divine Caress,
/// Earthly Star's detonation): <see cref="PressesPlanned"/>.
/// </para>
/// <para>Framework thread only. Previews never use anything (the plugin passes only the live session).</para>
/// </remarks>
internal sealed class AutoExecutor
{
    /// <summary>Seconds between two automatic uses (an animation lock is about 0.6 s).</summary>
    public const double MinInterval = 0.6;

    /// <summary>Seconds before a use the game refused is tried again.</summary>
    public const double RetryAfter = 1.0;

    /// <summary>Uses the game refused before a call is left to the player.</summary>
    public const int MaxTries = 3;

    /// <summary>An off-GCD action waits while the GCD comes back within this many seconds (it would delay it).</summary>
    public const double WeaveWindow = 0.6;

    private static readonly AutoTarget[] EnemyThenSelf = [AutoTarget.Enemy, AutoTarget.Self];

    private readonly Dictionary<Reminder, Attempt> attempts = [];
    private readonly List<Reminder> stale = [];
    private EncounterSession? session;
    private double lastUse = double.NegativeInfinity;

    /// <summary>The last automatic uses, oldest first.</summary>
    public RingBuffer<AutoUse> Recent { get; } = new(20);

    /// <summary>
    /// True for an action MitCue may use for the player: one with a known target kind that is no limit break, no movement,
    /// and no action on another player's position or enmity (an "other" action that is not self-only: Rescue, Shirk,
    /// Provoke, Cover, Esuna, Afflatus Misery, Energy Drain).
    /// </summary>
    public static bool MayUse(ActionInfo info) => info.Target != ActionTarget.Unknown && info.Kind switch
    {
        ActionKind.LimitBreak or ActionKind.Movement => false,
        ActionKind.Other => info.Target == ActionTarget.Self,
        _ => true,
    };

    /// <summary>
    /// True when the button of <paramref name="planned"/>, which fires <paramref name="adjusted"/> now, does what the call
    /// asks: the same action; one of its upgrades or the base action it upgrades (Succor and Concitation, Heart of Stone
    /// and Heart of Corundum); or a form another action gave the button (Manifestation for Adloquium in Seraphism,
    /// Eukrasian Prognosis for Prognosis after Eukrasia). Not a follow-up of the planned action itself (Divine Caress
    /// after Temperance, Stellar Detonation, Horoscope's second press), nor a row the catalog does not know (Liturgy of
    /// the Bell's second press): those would spend what the call placed.
    /// </summary>
    public static bool PressesPlanned(IActionCatalog actions, uint planned, uint adjusted)
    {
        if (adjusted == planned)
            return true;
        if (adjusted == 0)
            return false;
        if (SameUpgradeLine(actions, planned, adjusted))
            return true;
        return actions.Get(adjusted)?.FollowUpOf is { } parent && parent != planned && !SameUpgradeLine(actions, parent, planned);
    }

    /// <summary>Forgets every attempt (the setting was turned off, or there is no live session).</summary>
    public void Clear()
    {
        this.attempts.Clear();
        this.session = null;
    }

    /// <summary>
    /// Uses at most one of the player's due calls of <paramref name="live"/>; returns it, or null when nothing was tried.
    /// </summary>
    /// <param name="live">The live session (never a preview).</param>
    /// <param name="now">Monotonic clock.</param>
    /// <param name="job">The player's current job.</param>
    /// <param name="game">The game side.</param>
    /// <param name="actions">The action catalog.</param>
    public AutoUse? Update(EncounterSession live, double now, Job job, IActionInvoker game, IActionCatalog actions)
    {
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(actions);
        if (live.IsPreview)
            return null;

        if (!ReferenceEquals(live, this.session))
        {
            this.attempts.Clear();
            this.session = live;
        }

        this.ForgetFinished();
        if (job == Job.None || job != live.Me.Job || now - this.lastUse < MinInterval || !game.CanActNow)
            return null;

        var all = live.Scheduler.All;
        for (var i = 0; i < all.Count; i++)
        {
            var reminder = all[i];
            if (!this.Ready(reminder, all, now))
                continue;

            var left = reminder.Latest - live.TimelineTime;
            foreach (var planned in reminder.ActionIds)
            {
                if (actions.Get(planned) is not { } info || !MayUse(info) || !info.UsableBy(job))
                    continue;

                var target = AutoTargets.ForCall(info.Target, reminder.Entry, job);
                if (target == AutoTarget.None)
                    continue;

                var adjusted = game.Adjust(planned);
                if (!PressesPlanned(actions, planned, adjusted))
                    continue;

                var fired = actions.Get(adjusted) ?? info;
                if (!fired.IsGcd && game.GcdRemaining is > 0 and < WeaveWindow && left > WeaveWindow + MinInterval)
                    continue;

                // An enemy debuff goes on the enemy; one the game only takes on the player (Reprisal) goes on the player.
                foreach (var aim in target == AutoTarget.Enemy ? EnemyThenSelf : new[] { target })
                {
                    if (game.Resolve(aim) is not { } targetId || !game.CanUse(adjusted, aim, targetId))
                        continue;

                    var accepted = game.Use(adjusted, aim, targetId);
                    var attempt = this.attempts.TryGetValue(reminder, out var previous) ? previous : default;
                    this.attempts[reminder] = new Attempt(attempt.Tries + 1, now, accepted || attempt.Fired);
                    this.lastUse = now;
                    var use = new AutoUse(now, live.TimelineTime, adjusted, fired.Name, aim, accepted);
                    this.Recent.Add(use);
                    return use;
                }
            }
        }

        return null;
    }

    private static bool SameUpgradeLine(IActionCatalog actions, uint a, uint b) => Upgrades(actions, a, b) || Upgrades(actions, b, a);

    /// <summary>True when <paramref name="to"/> is reached from <paramref name="from"/> by following upgrades.</summary>
    private static bool Upgrades(IActionCatalog actions, uint from, uint to)
    {
        var current = actions.Get(from);
        for (var guard = 0; guard < 8 && current?.ReplacedBy is { } next; guard++)
        {
            if (next == to)
                return true;
            current = actions.Get(next);
        }

        return false;
    }

    private static bool Finished(ReminderState state) =>
        state is ReminderState.Done or ReminderState.Missed or ReminderState.Skipped or ReminderState.Passed;

    /// <summary>True when the call is due, not used yet by MitCue, and its turn has come (the steps of a sequence in order).</summary>
    private bool Ready(Reminder reminder, IReadOnlyList<Reminder> all, double now)
    {
        if (reminder.State != ReminderState.Due || !reminder.IsAction || reminder.Entry.Optional || reminder.UsedAt != null)
            return false;
        if (this.attempts.TryGetValue(reminder, out var attempt)
            && (attempt.Fired || attempt.Tries >= MaxTries || now - attempt.Last < RetryAfter))
        {
            return false;
        }

        if (reminder.Entry.Seq)
        {
            foreach (var other in all)
            {
                if (ReferenceEquals(other.Entry, reminder.Entry) && other.ItemIndex < reminder.ItemIndex && !Finished(other.State))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Drops the attempts of calls that are no longer due: done, missed, or back to pending after a wipe or a rewind, so
    /// the next pull uses them again.
    /// </summary>
    private void ForgetFinished()
    {
        if (this.attempts.Count == 0)
            return;
        this.stale.Clear();
        foreach (var reminder in this.attempts.Keys)
        {
            if (reminder.State != ReminderState.Due)
                this.stale.Add(reminder);
        }

        foreach (var reminder in this.stale)
            this.attempts.Remove(reminder);
    }

    private readonly record struct Attempt(int Tries, double Last, bool Fired);
}
