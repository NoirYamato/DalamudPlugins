using MitCue.Core;
using MitCue.Core.Data;
using MitCue.Core.Plans;
using MitCue.Import;
using MitCue.Runtime;
using MitCue.Util;

namespace MitCue.Plans;

/// <summary>Where a stored plan came from.</summary>
internal enum PlanOrigin
{
    /// <summary>Shipped inside the plugin (read-only).</summary>
    Bundled,

    /// <summary>Imported or saved by the user (ConfigDirectory/plans/&lt;id&gt;.json).</summary>
    User,
}

/// <summary>A plan known to the <see cref="PlanStore"/>.</summary>
internal sealed class StoredPlan
{
    /// <summary>Wraps a loaded plan.</summary>
    public StoredPlan(MitPlan plan, PlanOrigin origin, string location)
    {
        this.Plan = plan;
        this.Origin = origin;
        this.Location = location;
    }

    /// <summary>The plan itself.</summary>
    public MitPlan Plan { get; }

    /// <summary>Bundled or user plan.</summary>
    public PlanOrigin Origin { get; }

    /// <summary>File path (user plans) or embedded resource path (bundled plans).</summary>
    public string Location { get; }

    /// <summary>Plan id.</summary>
    public string Id => this.Plan.Id;

    /// <summary>Bundled plans cannot be deleted or overwritten in place.</summary>
    public bool IsReadOnly => this.Origin == PlanOrigin.Bundled;

    /// <summary>Name for lists and combos.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(this.Plan.Name) ? this.Plan.Id : this.Plan.Name;

    /// <summary>"bundled" / "user", plus the import source kind when known.</summary>
    public string SourceLabel
    {
        get
        {
            var origin = this.Origin == PlanOrigin.Bundled ? "bundled" : "user";
            return this.Plan.Source?.Kind is { Length: > 0 } kind ? $"{origin}, {kind}" : origin;
        }
    }
}

/// <summary>
/// User plans (JSON files in ConfigDirectory/plans) plus read-only bundled plans (embedded YAML),
/// the active plan per fight and job, and the "which column is me" mapping per plan and job.
/// Used from the framework thread and from Draw (both the game's main thread).
/// </summary>
internal sealed class PlanStore
{
    /// <summary>
    /// The bundled plan a job gets when the player has chosen none, keyed like <see cref="ActiveKey"/> (plan ids of
    /// plans/*.yaml). DESIGN D2: the White Mage (H1) follows "NoirMit - WHM" (made from Carry the Clear's White Mage
    /// tab) and the Scholar (H2) follows LPDU. Explicit, so a bundled plan added later cannot change what they get:
    /// "Carry the Clear - SCH" (plans/top-ctc-sch.yaml) sorts before LPDU and has a Scholar column, but a Scholar gets it
    /// only by choosing it.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string> BundledDefaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["top/WHM"] = "335b6c4f-3684-55e0-a8d0-3e78724ef200", // plans/top-noirmit-whm.yaml: NoirMit - WHM (the id it had as Carry the Clear – WHM)
        ["top/SCH"] = "1f75e1e8-7321-566c-ae86-8568019fe914", // plans/top-lpdu.yaml: LPDU TOP Mitigation
    };

    /// <summary>
    /// Bundled plans that no job gets automatically: a player uses one only by choosing it in /mitcue > Plans (or with the
    /// share-code or import window's "make it my active plan"), as with "Carry the Clear - SCH". LPDU's TEA plan was the
    /// automatic TEA plan of every job it names in 0.1.0.7; since 0.1.0.8 the player chooses it, and a TEA plan of their
    /// own (also an in-game import of LPDU's sheet, a user plan with this id) is the automatic one again, as in 0.1.0.6.
    /// A choice saved in the settings stays.
    /// </summary>
    internal static readonly IReadOnlySet<string> OptInBundled = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "a5c2ab3b-a8c7-53e7-8a49-74e85a0777d7", // plans/tea-lpdu.yaml: LPDU TEA Heal/Mit
    };

    /// <summary>
    /// The bundled plans a configuration of version 1 (MitCue up to 0.1.0.6) did not have (<see cref="MigrateFromVersion1"/>):
    /// LPDU's TEA plan, the first bundled TEA plan.
    /// </summary>
    private static readonly IReadOnlySet<string> BundledSinceVersion2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "a5c2ab3b-a8c7-53e7-8a49-74e85a0777d7", // plans/tea-lpdu.yaml: LPDU TEA Heal/Mit
    };

    private readonly DirectoryInfo configDirectory;
    private readonly Configuration config;
    private readonly Action saveConfig;
    private readonly ErrorReporter errors;
    private readonly List<StoredPlan> plans = [];
    private readonly HashSet<string> bundledIds = new(StringComparer.OrdinalIgnoreCase); // also those a user copy replaces
    private readonly Dictionary<(string PlanId, Job Job, string? Slot, ulong Party), (MitPlan Plan, PlayerMapping Mapping, UnknownSeat? Seat)> suggestions = [];
    private int suggestionsRevision = -1;
    private bool userPlansUnread; // the last load could not list the plans folder or read a plan file (MigrateFromVersion1 waits)

    /// <summary>Creates the store; nothing is read until <see cref="EnsureLoaded"/>.</summary>
    public PlanStore(DirectoryInfo configDirectory, Configuration config, Action saveConfig, ErrorReporter errors)
    {
        this.configDirectory = configDirectory;
        this.config = config;
        this.saveConfig = saveConfig;
        this.errors = errors;
    }

    /// <summary>True after the first load.</summary>
    public bool Loaded { get; private set; }

    /// <summary>Incremented on every change to plans, active plans or mappings.</summary>
    public int Revision { get; private set; }

    /// <summary>
    /// Checks a user plan against its fight and the action catalog (the plugin sets <see cref="PlanChecks"/>), or null
    /// for no checks. Share codes and plan files in the plans folder reach the store without the import window's review:
    /// their problems go to the Problems list and the share-code message.
    /// </summary>
    public Func<MitPlan, IReadOnlyList<string>>? Check { get; set; }

    /// <summary>Folder holding user plans.</summary>
    public string PlansDirectory => Path.Combine(this.configDirectory.FullName, "plans");

    /// <summary>Every known plan (user plans first, then bundled; each group by fight and name).</summary>
    public IReadOnlyList<StoredPlan> All => this.plans;

    /// <summary>Config key for the active plan of a fight and job, e.g. "top/WHM".</summary>
    public static string ActiveKey(string fightKey, Job job) => $"{fightKey.ToLowerInvariant()}/{job}";

    /// <summary>Config key for the column choice of a plan and job, e.g. "6f1c…/SCH".</summary>
    public static string MappingKey(string planId, Job job) => $"{planId}/{job}";

    /// <summary>Loads plans on first use (framework thread).</summary>
    public void EnsureLoaded()
    {
        if (!this.Loaded)
            this.Reload();
    }

    /// <summary>
    /// Re-reads bundled and user plans (a configuration of an older version is brought up to date by the first load that
    /// reads every plan file: <see cref="MigrateFromVersion1"/>).
    /// </summary>
    public void Reload()
    {
        this.Loaded = true;
        this.Revision++;
        this.plans.Clear();
        this.bundledIds.Clear();
        this.errors.ClearPrefix("plans.load");

        this.LoadBundled();
        this.LoadUser();
        this.SortPlans();
        this.MigrateFromVersion1();
    }

    /// <summary>The plan with this id, or null.</summary>
    public StoredPlan? Get(string? id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        foreach (var p in this.plans)
        {
            if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
                return p;
        }

        return null;
    }

    /// <summary>Plans for a fight key (e.g. "top").</summary>
    public IEnumerable<StoredPlan> ForFight(string fightKey) =>
        this.plans.Where(p => string.Equals(p.Plan.Fight, fightKey, StringComparison.OrdinalIgnoreCase));

    /// <summary>Jobs mentioned by a plan's columns and entries.</summary>
    public static IEnumerable<Job> JobsOf(MitPlan plan)
    {
        var jobs = new HashSet<Job>();
        foreach (var a in plan.Assignees)
        {
            if (a.Job is { } j && j != Job.None)
                jobs.Add(j);
        }

        foreach (var e in plan.Entries)
        {
            if (e.Who?.Job is { } j && j != Job.None)
                jobs.Add(j);
        }

        return jobs;
    }

    /// <summary>
    /// Saves (adds or replaces) a user plan as JSON. A user plan with the id of a bundled plan (its share code imported)
    /// takes the bundled plan's place, as when the plans are loaded. The column choices saved for a plan it replaces
    /// follow their columns (<see cref="CarryOver"/>).
    /// </summary>
    public bool Save(MitPlan plan, out string? error)
    {
        error = null;
        try
        {
            Normalize(plan);
            var json = PlanSerializer.ToJson(plan);
            Directory.CreateDirectory(this.PlansDirectory);
            var path = Path.Combine(this.PlansDirectory, SafeFileName(plan.Id) + ".json");
            var temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, path, overwrite: true);

            var replaced = this.plans.RemoveAll(p => string.Equals(p.Id, plan.Id, StringComparison.OrdinalIgnoreCase)) > 0;
            this.plans.Add(new StoredPlan(plan, PlanOrigin.User, path));
            this.SortPlans();
            this.errors.Clear(CheckKey(plan.Id)); // problems of the plan this one replaces (it is checked again on load)
            this.Revision++;
            if (replaced)
                this.CarryOverMappings(plan);
            return true;
        }
        catch (Exception ex)
        {
            error = ErrorReporter.Describe(ex);
            this.errors.Report("plans.save", "Saving a plan", ex);
            return false;
        }
    }

    /// <summary>
    /// Deletes a user plan (bundled plans cannot be deleted) and forgets its settings, unless a bundled plan with the
    /// same id comes back in its place (the user plan was a copy of it): the settings then stay with that plan.
    /// </summary>
    public bool Delete(string id, out string? error)
    {
        error = null;
        var stored = this.plans.FirstOrDefault(p => p.Origin == PlanOrigin.User && string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
        if (stored == null)
        {
            error = "Only imported plans can be deleted.";
            return false;
        }

        try
        {
            if (File.Exists(stored.Location))
                File.Delete(stored.Location);
        }
        catch (Exception ex)
        {
            error = ErrorReporter.Describe(ex);
            this.errors.Report("plans.delete", "Deleting a plan", ex);
            return false;
        }

        // Reload so a bundled plan with the same id (if the user copy overrode it) comes back.
        this.Reload();
        if (this.Get(id) == null)
        {
            foreach (var key in this.config.ActivePlans.Where(kv => string.Equals(kv.Value, id, StringComparison.OrdinalIgnoreCase)).Select(kv => kv.Key).ToList())
                this.config.ActivePlans.Remove(key);
            this.RemoveMappings(id);
            this.SaveConfig();
        }

        return true;
    }

    /// <summary>Imports a plan from a share code and saves it as a user plan (it becomes active only when chosen).</summary>
    public bool ImportShareCode(string code, out MitPlan? plan, out string message) =>
        this.ImportShareCode(code, Job.None, false, out plan, out message);

    /// <summary>
    /// Imports a plan from a share code and saves it as a user plan. With <paramref name="makeActive"/> it becomes the
    /// active plan for its fight as <paramref name="job"/> (the player's current job) when it has calls for that job
    /// (<see cref="CallsFor"/>); the message says which plan is active for that job afterwards.
    /// </summary>
    public bool ImportShareCode(string code, Job job, bool makeActive, out MitPlan? plan, out string message)
    {
        if (!this.ImportShareCodeCore(code, out plan, out message, out var problems))
            return false;

        if (job != Job.None)
        {
            var fightName = plan!.Fight.ToUpperInvariant();
            if (this.CallsFor(plan, job) == 0)
            {
                // A role sheet (columns by slot only) has calls for a job only in a slot of its role. Setting the slot does
                // not choose the plan (only plans with a column for the job are chosen automatically), so say both steps.
                // A usual slot that is set is the player's slot on every job of its role (their main's, often of another
                // role): changing it would take that job's slot calls away, so the slot's column is chosen for this job.
                var slots = this.SlotsWithCallsFor(plan, job);
                var assignees = plan.Assignees;
                var columns = slots.Select(slot => assignees.FirstOrDefault(a => (a.Job is null or Job.None) && Slots.TryNormalize(a.Slot, out var s) && s == slot)?.Key).ToList();
                message += slots.Count == 0
                    ? $" It has no calls for {job}: choose it under \"Active plans\" for the job it is for."
                    : this.config.DefaultSlot != null && columns.TrueForAll(c => c != null)
                        ? $" It has calls for {job} only in slot {string.Join(" or ", slots)}: choose it under \"Active plans\" for {job}, then its column {string.Join(" or ", columns.Select(c => $"\"{c}\""))} under \"My column\"."
                        : $" It has calls for {job} only in slot {string.Join(" or ", slots)}: set \"My usual party slot\" in General, then choose it under \"Active plans\" to use it.";
            }
            else
            {
                if (makeActive)
                    this.SetActive(plan.Fight, job, plan.Id);
                var active = this.ActivePlanFor(plan.Fight, job);
                message += active?.Id == plan.Id
                    ? $" It is your active plan for {fightName} as {job}."
                    : $" Your active plan for {fightName} as {job} stays \"{active?.DisplayName ?? "none"}\": choose this one under \"Active plans\" to use it.";
            }
        }

        if (problems.Count > 0)
            message += " " + PlanChecks.Summary(problems, max: 1) + " See Problems in /mitcue."; // each problem says what it does to the call
        return true;
    }

    /// <summary>
    /// How many calls of a plan the overlay shows as <paramref name="job"/>: those of the saved or suggested column
    /// (<see cref="MappingFor"/>) in the configured slot. A role sheet (columns by slot only, LPDU's job-less "M1") has
    /// calls for every job of the configured slot, although no column names the job (<see cref="JobsOf"/>). Notes for
    /// everyone (<see cref="PlanSelection.ForEveryone"/>: LPDU TEA's "Use Personals") are not counted: the overlay shows
    /// them, but they are no call of the job's, so a plan with only those has no calls for it.
    /// </summary>
    public int CallsFor(MitPlan plan, Job job)
    {
        if (job == Job.None)
            return 0;
        var mapping = this.MappingFor(plan, job);
        var me = new PlayerContext(job, 0, mapping.Slot ?? Slots.ForJob(this.config.DefaultSlot, job), mapping.AssigneeKey);
        return plan.Entries.Count(e => e != null && !PlanSelection.ForEveryone(e) && PlanSelection.Applies(e, me));
    }

    /// <summary>
    /// The slots of <paramref name="job"/>'s role (<see cref="Slots.Fits"/>) in which the overlay would show calls of the
    /// plan, with the saved or suggested column for that slot: where "My usual party slot" has to be for a role sheet.
    /// Notes for everyone are no call of a slot (<see cref="CallsFor"/>).
    /// </summary>
    private List<string> SlotsWithCallsFor(MitPlan plan, Job job)
    {
        var slots = new List<string>();
        foreach (var slot in Slots.Standard.Where(s => Slots.Fits(s, job)))
        {
            var mapping = this.SavedMapping(plan, job) ?? SuggestedMapping(plan, job, slot);
            var me = new PlayerContext(job, 0, mapping.Slot ?? slot, mapping.AssigneeKey);
            if (plan.Entries.Exists(e => e != null && !PlanSelection.ForEveryone(e) && PlanSelection.Applies(e, me)))
                slots.Add(slot);
        }

        return slots;
    }

    private bool ImportShareCodeCore(string code, out MitPlan? plan, out string message, out IReadOnlyList<string> problems)
    {
        problems = [];
        plan = null;
        code = code.Trim();
        if (code.Length == 0)
        {
            message = "Paste a share code first.";
            return false;
        }

        try
        {
            plan = PlanSerializer.FromShareCode(code);
        }
        catch (NotImplementedException ex)
        {
            message = ErrorReporter.Describe(ex);
            return false;
        }
        catch (FormatException ex)
        {
            // PlanSerializer's messages are written for players ("not a share code", "made by a newer MitCue", "damaged").
            message = ex.Message;
            return false;
        }
        catch (Exception ex)
        {
            message = "That is not a valid MitCue share code (" + ErrorReporter.Describe(ex) + ").";
            return false;
        }

        if (string.IsNullOrWhiteSpace(plan.Fight))
        {
            message = "The share code has no fight; it cannot be used.";
            return false;
        }

        if (!this.Save(plan, out var error))
        {
            message = "Import failed: " + error;
            return false;
        }

        message = $"Imported \"{plan.Name}\" ({plan.Entries.Count} entries, fight {plan.Fight}).";
        problems = this.CheckUserPlan(plan, $"share code \"{plan.Name}\"");
        return true;
    }

    /// <summary>
    /// Runs <see cref="Check"/> on a user plan and lists its problems as one warning in the Problems list (cleared on
    /// reload and when the plan is deleted). Never throws.
    /// </summary>
    private IReadOnlyList<string> CheckUserPlan(MitPlan plan, string what)
    {
        var key = CheckKey(plan.Id);
        this.errors.Clear(key);
        if (this.Check is not { } check)
            return [];
        try
        {
            var problems = check(plan);
            if (problems.Count > 0)
                this.errors.Warn(key, $"Checking the plan \"{plan.Name}\" ({what})", PlanChecks.Summary(problems, max: 5));
            return problems;
        }
        catch (Exception ex)
        {
            this.errors.Report(key, $"Checking the plan \"{plan.Name}\" ({what})", ex);
            return [];
        }
    }

    /// <summary>The share code of a plan, or null with an error message.</summary>
    public string? ExportShareCode(MitPlan plan, out string? error)
    {
        error = null;
        try
        {
            return PlanSerializer.ToShareCode(plan);
        }
        catch (Exception ex)
        {
            error = ErrorReporter.Describe(ex);
            this.errors.Report("plans.export", "Creating a share code", ex);
            return null;
        }
    }

    /// <summary>
    /// The active plan for a fight and job: the user's choice when set, otherwise (<paramref name="automatic"/> = true)
    /// the bundled plan meant for the job (<see cref="BundledDefaults"/>), else the first other bundled plan by name with a
    /// column or entries for the job that is not opt-in (<see cref="OptInBundled"/>), else the first of the user's own
    /// plans for it. Null when there is none or the user chose "no plan". The share code of a bundled plan (a user plan
    /// with its id: <see cref="Save"/>) takes that plan's place in this order too, so importing LPDU TOP's own share code
    /// keeps it the automatic plan, whatever other plans the player has for the fight. The copy of an opt-in plan is one
    /// of the player's own plans, in their order.
    /// </summary>
    /// <remarks>
    /// A plan the user imports (or receives as a share code) replaces a bundled plan only when they choose it: the import
    /// window's "Make it my active plan" and the share-code import's checkbox do that, and so does the Plans page. So a
    /// White Mage who imports the co-healer's LPDU share code to look at it keeps NoirMit - WHM. TEA's only bundled plan
    /// (LPDU's TEA sheet) is opt-in (<see cref="OptInBundled"/>): no job gets it unchosen. Where no bundled plan covers the
    /// job (DMU ships none, TEA's is opt-in), the user's own plan is the automatic one. While the settings are still at
    /// version 1 (<see cref="MigrateFromVersion1"/> waits for a plan file it could not read), a job keeps the plan version
    /// 1 gave it automatically; a job version 1 gave none gets this order's plan.
    /// </remarks>
    public StoredPlan? ActivePlanFor(string fightKey, Job job, out bool automatic)
    {
        automatic = false;
        var key = ActiveKey(fightKey, job);
        if (this.config.ActivePlans.TryGetValue(key, out var id))
        {
            if (id.Length == 0)
                return null; // explicitly "no plan"

            var chosen = this.Get(id);
            if (chosen != null && string.Equals(chosen.Plan.Fight, fightKey, StringComparison.OrdinalIgnoreCase))
                return chosen;
        }

        automatic = true;
        if (this.config.Version < 2 && this.Version1Plan(fightKey, job) is { } before)
            return before;
        var candidates = this.ForFight(fightKey).Where(p => JobsOf(p.Plan).Contains(job) && !IsOptIn(p)).ToList();

        // By id: a share code of a bundled plan replaces it in the list (same id) and stays the plan meant for the job, and
        // in the bundled plans' place (user plans are listed first, so it is sorted in among them by name).
        if (BundledDefaults.TryGetValue(key, out var defaultId) && candidates.FirstOrDefault(p => string.Equals(p.Id, defaultId, StringComparison.OrdinalIgnoreCase)) is { } recommended)
            return recommended;
        return candidates.Where(p => this.bundledIds.Contains(p.Id) && !OptInBundled.Contains(p.Id)).OrderBy(p => p.DisplayName, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault()
               ?? candidates.FirstOrDefault();
    }

    /// <summary>A bundled plan that a job gets only when the player chooses it (<see cref="OptInBundled"/>).</summary>
    internal static bool IsOptIn(StoredPlan plan) => plan.Origin == PlanOrigin.Bundled && OptInBundled.Contains(plan.Id);

    /// <summary>The active plan for a fight and job (see <see cref="ActivePlanFor(string, Job, out bool)"/>).</summary>
    public StoredPlan? ActivePlanFor(string fightKey, Job job) => this.ActivePlanFor(fightKey, job, out _);

    /// <summary>
    /// Settings version 1 to 2, once, on the first load that reads every plan file: where a fight and job now get another
    /// plan automatically than with version 1, the plan they had is chosen for them, so an update never changes a player's
    /// plan unasked. Version 1 had no bundled TEA plan (<see cref="BundledSinceVersion2"/>): the player's own TEA plan (the
    /// first by name that names the job) was the job's automatic plan, also after a share-code import with the box unticked
    /// or a plan file put in the plans folder, and in 0.1.0.7 LPDU TEA took its place (since 0.1.0.8 it is opt-in:
    /// <see cref="OptInBundled"/>, so TEA's automatic plans are version 1's again and nothing is pinned for them). Version 1 also ranked the share code
    /// of a bundled plan among the player's own plans (<see cref="ActivePlanFor(string, Job, out bool)"/>). Choices made in
    /// /mitcue > Plans, "no plan" included, stay, and so do the automatic plans that are the same as before (TOP's
    /// bundled plans).
    /// </summary>
    /// <remarks>
    /// A plan file that could not be read (another program holds it, its cloud folder is offline) may hold the plan a job
    /// had, or the one it chose: the migration then waits, with no pins, the settings at version 1 and nothing saved, and
    /// the next load (the next start, "Reload plans") tries again. Until then each job keeps the plan version 1 gave it
    /// (<see cref="ActivePlanFor(string, Job, out bool)"/>). A file that reads but does not parse is no plan in any version
    /// and does not hold it up.
    /// </remarks>
    private void MigrateFromVersion1()
    {
        if (this.config.Version >= 2 || this.userPlansUnread)
            return;

        this.config.Version = 2; // ActivePlanFor gives version 2's automatic plans from here on
        foreach (var fight in this.plans.Select(p => p.Plan.Fight).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
        {
            foreach (var job in this.ForFight(fight).SelectMany(p => JobsOf(p.Plan)).Distinct().ToList())
            {
                var before = this.Version1Plan(fight, job);
                var now = this.ActivePlanFor(fight, job, out var automatic);
                if (automatic && before != null && !string.Equals(before.Id, now?.Id, StringComparison.OrdinalIgnoreCase))
                    this.config.ActivePlans[ActiveKey(fight, job)] = before.Id;
            }
        }

        this.SaveConfig();
    }

    /// <summary>The plan a fight and job got automatically with settings version 1 (<see cref="MigrateFromVersion1"/>).</summary>
    private StoredPlan? Version1Plan(string fightKey, Job job)
    {
        var candidates = this.ForFight(fightKey)
            .Where(p => JobsOf(p.Plan).Contains(job) && !(p.Origin == PlanOrigin.Bundled && BundledSinceVersion2.Contains(p.Id)))
            .ToList();
        if (BundledDefaults.TryGetValue(ActiveKey(fightKey, job), out var defaultId) && candidates.FirstOrDefault(p => string.Equals(p.Id, defaultId, StringComparison.OrdinalIgnoreCase)) is { } recommended)
            return recommended;
        return candidates.FirstOrDefault(p => p.Origin == PlanOrigin.Bundled) ?? candidates.FirstOrDefault();
    }

    /// <summary>Sets the active plan: an id, <c>""</c> for "no plan", or null for automatic.</summary>
    public void SetActive(string fightKey, Job job, string? planId)
    {
        var key = ActiveKey(fightKey, job);
        if (planId == null)
            this.config.ActivePlans.Remove(key);
        else
            this.config.ActivePlans[key] = planId;
        this.SaveConfig();
    }

    /// <summary>
    /// The user's saved column choice for a plan when playing <paramref name="job"/>, or null. A choice saved by an
    /// older version for the whole plan still counts, unless its column belongs to another job.
    /// </summary>
    public PlayerMapping? SavedMapping(MitPlan plan, Job job)
    {
        var mappings = this.config.PlayerMappings;
        if (mappings.TryGetValue(MappingKey(plan.Id, job), out var saved))
            return saved;
        return mappings.TryGetValue(plan.Id, out var legacy) && Fits(plan, legacy, job) ? legacy : null;
    }

    /// <summary>
    /// The saved mapping for this job, or the automatic suggestion (<see cref="PlayerMapping.IsSuggestion"/> = true).
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <param name="job">The player's job.</param>
    /// <param name="party">
    /// The jobs in the player's party when known (the live session, the Plans page's row of the current job): the
    /// suggestion then follows the team composition the party plays (<see cref="ColumnSuggestion.JobColumn"/>).
    /// </param>
    public PlayerMapping MappingFor(MitPlan plan, Job job, IReadOnlyCollection<Job>? party = null)
    {
        if (this.SavedMapping(plan, job) is { } saved)
            return saved;
        var suggestion = this.Suggested(plan, job, party).Mapping;
        return new PlayerMapping { AssigneeKey = suggestion.AssigneeKey, Slot = suggestion.Slot, IsSuggestion = true };
    }

    /// <summary>
    /// The player's slot in a plan when the automatic column choice (<see cref="MappingFor"/>) has to guess it or cannot
    /// give one (<see cref="ColumnSuggestion.SeatUnknown"/>: LPDU TEA's tanks and Monk without a usual slot); null when it
    /// is known, and when the player chose their column for the plan and job.
    /// </summary>
    public UnknownSeat? UnknownSeatFor(MitPlan plan, Job job, IReadOnlyCollection<Job>? party = null) =>
        this.SavedMapping(plan, job) != null ? null : this.Suggested(plan, job, party).Seat;

    /// <summary>
    /// What to tell a player whose slot in a plan is a guess or not known (<see cref="UnknownSeatFor"/>), or null: the slot
    /// guessed, or that the slot's calls are not shown, and how to give the slot. "My usual party slot" gives it in every
    /// plan; when the usual slot is one of another role (the player's main's), changing it would take that role's slot
    /// calls away, so the slot's column under "My column" is named instead, as for a share code
    /// (<see cref="ImportShareCode(string, Job, bool, out MitPlan?, out string)"/>), where that column has the job's calls
    /// too (the plan has no column for the job).
    /// </summary>
    public string? SeatHint(MitPlan plan, Job job, IReadOnlyCollection<Job>? party = null)
    {
        if (this.UnknownSeatFor(plan, job, party) is not { } seat)
            return null;

        // The slots to choose from (the others than the one guessed) and their columns: LPDU TEA's "Tank 2".
        var slots = seat.Slots.Where(s => s != seat.Guess).ToList();
        var columns = slots.Select(slot => plan.Assignees.FirstOrDefault(a => (a.Job is null or Job.None) && Slots.TryNormalize(a.Slot, out var s) && s == slot)?.Key).ToList();
        var byColumn = columns.TrueForAll(c => c != null) && ColumnSuggestion.JobColumn(plan, job, this.config.DefaultSlot, party) == null;
        const string UsualSlot = "set \"My usual party slot\" in /mitcue > General";
        var column = $"choose {string.Join(" or ", columns.Select(c => $"\"{c}\""))} under \"My column\" in /mitcue > Plans";
        var how = !byColumn ? UsualSlot : this.config.DefaultSlot == null ? $"{UsualSlot}, or {column}" : column;
        return seat.Guess != null
            ? $"Your slot is a guess: {seat.Guess} (the plan has {job} calls in {string.Join(" and ", seat.Slots)}). If you play {string.Join(" or ", slots)}, {how}."
            : $"Your slot ({string.Join(" or ", seat.Slots)}) is not known, so its calls are not shown: {how}.";
    }

    /// <summary>
    /// The automatic column choice and its unknown slot for a plan and job, cached: they read every entry of the plan a few
    /// times and the Plans page asks for them every frame. Kept until the plans change (stored plans are replaced, not edited
    /// in place), the configured slot or the party does.
    /// </summary>
    private (MitPlan Plan, PlayerMapping Mapping, UnknownSeat? Seat) Suggested(MitPlan plan, Job job, IReadOnlyCollection<Job>? party)
    {
        if (this.suggestionsRevision != this.Revision)
        {
            this.suggestions.Clear();
            this.suggestionsRevision = this.Revision;
        }

        var key = (plan.Id, job, this.config.DefaultSlot, party is { Count: > 0 } ? PartyJobs.Mask(party) : 0UL);
        if (!this.suggestions.TryGetValue(key, out var suggestion) || !ReferenceEquals(suggestion.Plan, plan))
        {
            suggestion = (plan, SuggestedMapping(plan, job, this.config.DefaultSlot, party), ColumnSuggestion.SeatUnknown(plan, job, this.config.DefaultSlot, party));
            this.suggestions[key] = suggestion;
        }

        return suggestion;
    }

    /// <summary>
    /// The automatic column choice for a plan and job (<see cref="PlayerMapping.IsSuggestion"/> = true): what
    /// <see cref="MappingFor"/> returns when nothing is saved (<see cref="ColumnSuggestion.Suggest"/>). It is the job's
    /// column (<see cref="ColumnMapping"/>), which shows the job-less calls of the player's slot too, unless that leaves
    /// out some of the player's calls (a sheet with a column per phase, "SCH" and "H2 SCH"); then the narrowest choice
    /// that has them too and no call of another column, the same one an import saves. Columns of the job for other team
    /// compositions (LPDU's other tank pairs) are alternatives, never added to it.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <param name="job">The player's job.</param>
    /// <param name="defaultSlot">The configured slot, if any.</param>
    /// <param name="party">The jobs in the player's party, when known.</param>
    public static PlayerMapping SuggestedMapping(MitPlan plan, Job job, string? defaultSlot, IReadOnlyCollection<Job>? party = null) =>
        Suggestion(ColumnSuggestion.Suggest(plan, job, defaultSlot, party));

    /// <summary>
    /// The job's own column as a mapping (<see cref="PlayerMapping.IsSuggestion"/> = true), from
    /// <see cref="SuggestAssignee"/>; <see cref="SuggestedMapping"/> starts from it.
    /// </summary>
    public static PlayerMapping ColumnMapping(MitPlan plan, Job job, string? defaultSlot, IReadOnlyCollection<Job>? party = null) =>
        Suggestion(ColumnSuggestion.ForJob(plan, job, defaultSlot, party));

    /// <summary>A column choice of the core as a mapping (<see cref="PlayerMapping.IsSuggestion"/> = true).</summary>
    public static PlayerMapping Suggestion(ColumnPick pick) => new() { AssigneeKey = pick.AssigneeKey, Slot = pick.Slot, IsSuggestion = true };

    /// <summary>A mapping as a column choice of the core.</summary>
    public static ColumnPick Pick(PlayerMapping mapping) => new(mapping.AssigneeKey, mapping.Slot);

    /// <summary>
    /// Saves the column choice for a plan and job (null = back to the automatic suggestion). The other jobs keep
    /// theirs: a whole-plan choice saved by an older version is first copied to each of the plan's jobs it fits.
    /// </summary>
    public void SetMapping(MitPlan plan, Job job, PlayerMapping? mapping)
    {
        var mappings = this.config.PlayerMappings;
        if (mappings.Remove(plan.Id, out var legacy))
        {
            foreach (var other in JobsOf(plan))
            {
                if (other != job && Fits(plan, legacy, other))
                    mappings.TryAdd(MappingKey(plan.Id, other), Copy(legacy));
            }
        }

        if (mapping == null)
            mappings.Remove(MappingKey(plan.Id, job));
        else
            mappings[MappingKey(plan.Id, job)] = Copy(mapping);
        this.SaveConfig();
    }

    /// <summary>
    /// Suggests "my column": the assignee whose job is the current job (preferring the configured slot when
    /// several match), else the assignee whose slot is the configured slot (<see cref="ColumnSuggestion.JobColumn"/>).
    /// </summary>
    public static Assignee? SuggestAssignee(MitPlan plan, Job job, string? slot) => ColumnSuggestion.JobColumn(plan, job, slot);

    /// <summary>
    /// A column choice made for an earlier version of <paramref name="plan"/> (a re-import that replaces it), with its
    /// column's key as <paramref name="plan"/> names it when the key changed only by the characters an xlsx export removes
    /// from tab names: an import that kept the export's tab names has LPDU's "WARDRK WAR", one that restored Google's has
    /// "WAR/DRK WAR". The same mapping otherwise (also when it is null or its column is gone).
    /// </summary>
    public static PlayerMapping? CarryOver(MitPlan plan, PlayerMapping? mapping)
    {
        if (mapping?.AssigneeKey is not { } key || plan.Assignees.Exists(a => string.Equals(a.Key, key, StringComparison.OrdinalIgnoreCase)))
            return mapping;
        var form = ImportPipeline.WithoutExcelInvalidCharacters(key);
        var same = plan.Assignees.Where(a => ImportPipeline.WithoutExcelInvalidCharacters(a.Key) == form).ToList();
        return same.Count == 1 ? new PlayerMapping { AssigneeKey = same[0].Key, Slot = mapping.Slot, IsSuggestion = mapping.IsSuggestion } : mapping;
    }

    /// <summary>The saved column choices of a plan (every job, and an older whole-plan one) after it was replaced: <see cref="CarryOver"/>.</summary>
    private void CarryOverMappings(MitPlan plan)
    {
        var prefix = plan.Id + "/";
        var changed = false;
        foreach (var key in this.config.PlayerMappings.Keys.Where(k => string.Equals(k, plan.Id, StringComparison.OrdinalIgnoreCase) || k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            var mapping = this.config.PlayerMappings[key];
            if (CarryOver(plan, mapping) is { } carried && !ReferenceEquals(carried, mapping))
            {
                this.config.PlayerMappings[key] = Copy(carried);
                changed = true;
            }
        }

        if (changed)
            this.SaveConfig();
    }

    /// <summary>A mapping can be <paramref name="job"/>'s unless its column belongs to another job.</summary>
    private static bool Fits(MitPlan plan, PlayerMapping mapping, Job job)
    {
        if (mapping.AssigneeKey == null)
            return true;
        var column = plan.Assignees.FirstOrDefault(a => string.Equals(a.Key, mapping.AssigneeKey, StringComparison.OrdinalIgnoreCase));
        return column?.Job is not { } columnJob || columnJob == Job.None || columnJob == job;
    }

    private static PlayerMapping Copy(PlayerMapping mapping) => new() { AssigneeKey = mapping.AssigneeKey, Slot = mapping.Slot };

    /// <summary>The Problems-list key of a user plan's check results (under "plans.load", so a reload clears them).</summary>
    private static string CheckKey(string planId) => "plans.load.check." + planId;

    /// <summary>User plans first, then bundled plans; each group by fight and name.</summary>
    private void SortPlans() =>
        this.plans.Sort((a, b) =>
        {
            var c = a.Origin.CompareTo(b.Origin) * -1; // User (1) before Bundled (0)
            if (c != 0)
                return c;
            c = string.Compare(a.Plan.Fight, b.Plan.Fight, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.DisplayName, b.DisplayName, StringComparison.CurrentCultureIgnoreCase);
        });

    /// <summary>
    /// Repairs a plan read from text or a share code or built by the import window, writes slot synonyms ("D3", "T1")
    /// as the standard slot names and gives job-less entries of a column with a job that job
    /// (<see cref="PlanNormalizer.Normalize"/>, which every plan reader of the core applies too): <see cref="PlanSelection"/>
    /// compares slots by name, and the configured slot and a column picked in /mitcue > Plans are standard names, so an
    /// entry for "D3" would never be shown to the R1 player.
    /// </summary>
    private static void Normalize(MitPlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.Id))
            plan.Id = Guid.NewGuid().ToString("D");
        plan.Name ??= string.Empty;
        plan.Fight ??= string.Empty;
        plan.Assignees ??= [];
        plan.Entries ??= [];
        plan.Assignees.RemoveAll(a => a == null);
        plan.Entries.RemoveAll(e => e == null);
        foreach (var e in plan.Entries)
        {
            e.Who ??= new WhoSpec();
            e.Do ??= [];
        }

        PlanNormalizer.Normalize(plan);
    }

    private static string SafeFileName(string id)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = id.Select(c => invalid.Contains(c) || c == '.' ? '_' : c).ToArray();
        var name = new string(chars).Trim();
        return name.Length == 0 ? Guid.NewGuid().ToString("N") : name;
    }

    private void SaveConfig()
    {
        this.Revision++;
        this.saveConfig();
    }

    /// <summary>Forgets every column choice of a plan (all jobs, and an older whole-plan one).</summary>
    private void RemoveMappings(string planId)
    {
        var prefix = planId + "/";
        foreach (var key in this.config.PlayerMappings.Keys.Where(k => string.Equals(k, planId, StringComparison.OrdinalIgnoreCase) || k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
            this.config.PlayerMappings.Remove(key);
    }

    private void LoadBundled()
    {
        EmbeddedDataSource source;
        List<string> paths;
        try
        {
            source = EmbeddedDataSource.Plans();
            paths = source.List(string.Empty).Where(p => p.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)).ToList();
        }
        catch (Exception ex)
        {
            this.errors.Report("plans.load.bundled", "Listing bundled plans", ex);
            return;
        }

        foreach (var path in paths)
        {
            try
            {
                var plan = PlanSerializer.FromYaml(source.ReadText(path));
                Normalize(plan);
                this.bundledIds.Add(plan.Id);
                if (this.Get(plan.Id) == null)
                    this.plans.Add(new StoredPlan(plan, PlanOrigin.Bundled, path));
            }
            catch (Exception ex)
            {
                this.errors.Report("plans.load.bundled." + path, $"Reading bundled plan {path}", ex);
            }
        }
    }

    private void LoadUser()
    {
        this.userPlansUnread = false;
        string[] files;
        try
        {
            files = Directory.Exists(this.PlansDirectory) ? Directory.GetFiles(this.PlansDirectory, "*.json") : [];
        }
        catch (Exception ex)
        {
            this.userPlansUnread = true;
            this.errors.Report("plans.load.user", "Listing saved plans", ex);
            return;
        }

        Array.Sort(files, StringComparer.Ordinal);
        foreach (var file in files)
        {
            var read = false;
            try
            {
                var json = File.ReadAllText(file);
                read = true;
                var plan = PlanSerializer.FromJson(json);
                Normalize(plan);

                // A user plan overrides a bundled plan with the same id; duplicate user ids keep the first file.
                var existing = this.Get(plan.Id);
                if (existing is { Origin: PlanOrigin.User })
                {
                    this.errors.Warn("plans.load.dup." + plan.Id, "Reading saved plans", $"{Path.GetFileName(file)} has the same plan id as {Path.GetFileName(existing.Location)}; ignored.");
                    continue;
                }

                if (existing != null)
                    this.plans.Remove(existing);
                this.plans.Add(new StoredPlan(plan, PlanOrigin.User, file));
                this.CheckUserPlan(plan, Path.GetFileName(file));
            }
            catch (Exception ex)
            {
                if (!read)
                    this.userPlansUnread = true; // not read (locked, offline): it may hold a plan, unlike a file that does not parse
                this.errors.Report("plans.load.user." + Path.GetFileName(file), $"Reading saved plan {Path.GetFileName(file)}", ex);
            }
        }
    }
}
