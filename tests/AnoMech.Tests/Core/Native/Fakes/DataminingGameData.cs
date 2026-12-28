using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

// Real sheet rows from the ffxiv-datamining CSVs that AnoMech.Tests.csproj downloads at build.
// Mirrors GameData's mapping column for column; sheets are loaded once per test run.
internal sealed class DataminingGameData(FakeRsvFunctions rsv) : IGameData
{
    private static readonly Lazy<Sheet> Actions = Load("Action");
    private static readonly Lazy<Sheet> BNpcBases = Load("BNpcBase");
    private static readonly Lazy<Sheet> BNpcCustomizes = Load("BNpcCustomize");
    private static readonly Lazy<Sheet> BNpcNames = Load("BNpcName");
    private static readonly Lazy<Sheet> CharaMakeCustomizes = Load("CharaMakeCustomize");
    private static readonly Lazy<Sheet> CharaMakeTypes = Load("CharaMakeType");
    private static readonly Lazy<Sheet> ClassJobs = Load("ClassJob");
    private static readonly Lazy<Sheet> ClassJobCategories = Load("ClassJobCategory");
    private static readonly Lazy<Sheet> Items = Load("Item");
    private static readonly Lazy<Sheet> Knockbacks = Load("Knockback");
    private static readonly Lazy<Sheet> ModelCharas = Load("ModelChara");
    private static readonly Lazy<Sheet> ModelSkeletons = Load("ModelSkeleton");
    private static readonly Lazy<Sheet> NpcEquips = Load("NpcEquip");
    private static readonly Lazy<Sheet> Omens = Load("Omen");
    private static readonly Lazy<Sheet> Statuses = Load("Status");
    private static readonly Lazy<Sheet> TerritoryTypes = Load("TerritoryType");
    private static readonly Lazy<Sheet> Transformations = Load("Transformation");
    private static readonly Lazy<Sheet> ContentFinderConditions = Load("ContentFinderCondition");
    private static readonly Lazy<Sheet> Weathers = Load("Weather");

    public ActionRow? Action(uint actionId)
    {
        if (Actions.Value.Row(actionId) is not { } row) return null;
        return new ActionRow(
            actionId,
            rsv.Resolve(row.Text("Name")),
            row.UInt("Cast100ms") / 10f,
            (CastType)row.Byte("CastType"),
            row.Byte("EffectRange"),
            row.Byte("XAxisModifier"),
            OmenPath(row.UInt("Omen")),
            OmenPath(row.UInt("OmenAlt")),
            row.UInt("ActionCategory"),
            row.Bool("CanTargetSelf"),
            row.Bool("CanTargetParty"),
            row.SByte("AttackType"),
            row.Byte("Aspect"),
            row.Bool("TargetArea"),
            row.Bool("IsPlayerAction"),
            row.Byte("ClassJobLevel"),
            row.UInt("ClassJobCategory"))
        {
            ComboFrom = row.UInt("ActionCombo"),
            PreservesCombo = row.Bool("PreservesCombo"),
            CostType = row.Byte("PrimaryCostType"),
            Cost = (ushort)row.UInt("PrimaryCostValue"),
            Range = row.SByte("Range"),
            RecastSeconds = row.UInt("Recast100ms") / 10f,
            MaxCharges = row.Byte("MaxCharges"),
        };
    }

    // Every action a player presses outside PvP.
    public static IEnumerable<uint> PlayerActionIds()
        => Actions.Value.Ids.Where(id => Actions.Value.Row(id) is { } row && row.Bool("IsPlayerAction") && !row.Bool("IsPvP"));

    // Who a weapon or shield is for, where it's worn (EquipSlotCategory: 1 the main hand, 2 the off hand, 13 both) and its item
    // level.
    public static (uint ClassJobCategory, uint Slot, uint ItemLevel)? Item(uint itemId)
        => Items.Value.Row(itemId) is { } row ? (row.UInt("ClassJobCategory"), row.UInt("EquipSlotCategory"), row.UInt("LevelItem")) : null;

    public KnockbackRow? Knockback(uint knockbackId)
        => Knockbacks.Value.Row(knockbackId) is { } row
            ? new KnockbackRow(knockbackId, row.Byte("Distance"), row.Byte("Speed"), row.Byte("Direction"))
            : null;

    public ClassJobRow? ClassJob(uint classJobId)
        => ClassJobs.Value.Row(classJobId) is { } row
            ? new ClassJobRow(classJobId, row.UInt("LimitBreak1"), row.UInt("LimitBreak2"), row.UInt("LimitBreak3"))
            : null;

    public BNpcBaseRow? BNpcBase(uint bnpcBaseId)
        => BNpcBases.Value.Row(bnpcBaseId) is { } row
            ? new BNpcBaseRow(bnpcBaseId, row.Float("Scale"), row.UInt("ModelChara"), Looks(row.UInt("NpcEquip"), row.UInt("BNpcCustomize")))
            : null;

    private static NpcAppearance? Looks(uint npcEquip, uint customize)
    {
        var gear = npcEquip != 0 && NpcEquips.Value.Row(npcEquip) is { } equip ? Gear(equip) : null;
        return customize != 0 && BNpcCustomizes.Value.Row(customize) is { } body
            ? (gear ?? new NpcAppearance()) with { Customize = body.BytesAfterTheId() }
            : gear;
    }

    private static NpcAppearance Gear(SheetRow equip)
    {
        return new NpcAppearance(
            MainHand: equip.ULong("ModelMainHand") | (ulong)equip.UInt("DyeMainHand") << 48,
            OffHand: equip.ULong("ModelOffHand") | (ulong)equip.UInt("DyeOffHand") << 48,
            Equipment: [.. "Head Body Hands Legs Feet Ears Neck Wrists RightRing LeftRing".Split(' ')
                .Select(piece => equip.UInt($"Model{piece}") | equip.UInt($"Dye{piece}") << 24)]);
    }

    public ModelCharaRow? ModelChara(uint modelCharaId)
        => ModelCharas.Value.Row(modelCharaId) is { } row
            ? new ModelCharaRow(modelCharaId, row.Byte("Type"), row.UShort("Model"), row.Float("Radius"))
            : null;

    public ModelSkeletonRow? ModelSkeleton(uint skeletonId)
        => ModelSkeletons.Value.Row(skeletonId) is { } row
            ? new ModelSkeletonRow(skeletonId, row.Float("Radius"))
            : null;

    // Read for every status of everyone on every frame, so each row is built once; only its name can change in a run.
    private static readonly ConcurrentDictionary<ushort, StatusRow?> StatusRows = new();

    public StatusRow? Status(ushort statusId)
        => StatusRows.GetOrAdd(statusId, BuildStatus) is not { } row ? null
            : rsv.Resolve(row.Name) is var name && ReferenceEquals(name, row.Name) ? row : row with { Name = name };

    private static StatusRow? BuildStatus(ushort statusId)
        => Statuses.Value.Row(statusId) is { } row
            ? new StatusRow(statusId, row.Text("Name"), row.Bool("LockMovement"), row.Bool("LockActions"), row.Bool("LockControl"), row.Byte("MaxStacks"),
                row.Byte("ParamEffect"), row.Bool("CanDispel"), row.Byte("ExclusionGroup"), row.Bool("Transfiguration"))
            : null;

    public TransformationRow? Transformation(uint transformationId)
        => Transformations.Value.Row(transformationId) is { } row
            ? new TransformationRow(transformationId, row.UInt("BNpcName"))
            : null;

    public TerritoryTypeRow? TerritoryType(uint territoryId)
        => TerritoryTypes.Value.Row(territoryId) is { } row
            ? new TerritoryTypeRow(territoryId, row.UInt("ContentFinderCondition"))
            : null;

    public ContentFinderConditionRow? ContentFinderCondition(uint contentFinderConditionId)
        => ContentFinderConditions.Value.Row(contentFinderConditionId) is { } row
            ? new ContentFinderConditionRow(contentFinderConditionId, row.Byte("ClassJobLevelSync"), row.UInt("Image"))
            : null;

    // Every run deals its party from these, so each row is built once.
    private static readonly ConcurrentDictionary<uint, CharaMakeTypeRow?> CharaMakeTypeRows = new();
    private const int CharaMakeMenus = 28;
    private const int SubMenuParams = 100;
    private const int SubMenuGraphics = 10;

    public CharaMakeTypeRow? CharaMakeType(uint charaMakeTypeId) => CharaMakeTypeRows.GetOrAdd(charaMakeTypeId, BuildCharaMakeType);

    private static CharaMakeTypeRow? BuildCharaMakeType(uint charaMakeTypeId)
        => CharaMakeTypes.Value.Row(charaMakeTypeId) is { } row
            ? new CharaMakeTypeRow(charaMakeTypeId, row.Byte("Race"), row.Byte("Tribe"), row.Byte("Gender"),
                [.. Enumerable.Range(0, CharaMakeMenus).Select(i => $"CharaMakeStruct[{i}]").Where(menu => row.UInt($"{menu}.Menu") != 0)
                    .Select(menu => new CharaMakeMenu(row.UInt($"{menu}.Customize"), (CharaMakeMenuType)row.Byte($"{menu}.SubMenuType"), row.Byte($"{menu}.SubMenuNum"),
                        [.. Enumerable.Range(0, SubMenuParams).Select(i => row.UInt($"{menu}.SubMenuParam[{i}]"))],
                        [.. Enumerable.Range(0, SubMenuGraphics).Select(i => row.Byte($"{menu}.SubMenuGraphic[{i}]"))]))])
            : null;

    public byte? CharaMakeFeature(uint charaMakeCustomizeId) => CharaMakeCustomizes.Value.Row(charaMakeCustomizeId)?.Byte("FeatureID");

    // A column per ClassJob, named by its Abbreviation.
    public bool ClassJobCategoryIncludes(uint classJobCategoryId, byte classJob)
        => ClassJobCategories.Value.Row(classJobCategoryId) is { } category
           && ClassJobs.Value.Row(classJob) is { } job
           && category.Bool(job.Text("Abbreviation"));

    public string? BNpcName(uint nameId) => NonEmpty(Resolve(BNpcNames.Value.Row(nameId)?.Text("Singular")));

    // Not among the sheets here: a stand-in row that tells the scales apart, in tenths.
    public byte? ModelScaleRow(float scale) => (byte)MathF.Round(scale * 10f);

    public bool WeatherExists(byte weatherId) => Weathers.Value.Row(weatherId) is not null;

    public bool FileExists(string path) => true;

    private static string? OmenPath(uint omenId)
        => omenId != 0 && Omens.Value.Row(omenId) is { } omen ? omen.Text("Path") : null;

    private string? Resolve(string? text) => text == null ? null : rsv.Resolve(text);

    private static string? NonEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static Lazy<Sheet> Load(string name) => new(() =>
    {
        var path = Path.Combine(AppContext.BaseDirectory, "datamining", name + ".csv");
        if (!File.Exists(path))
            throw new FileNotFoundException($"{name}.csv was not downloaded; add {name} to the DataminingSheet items in AnoMech.Tests.csproj.", path);

        var text = File.ReadAllText(path);
        var pos = 0;
        var header = ReadRecord(text, ref pos);
        var columns = new Dictionary<string, int>();
        for (var i = 0; i < header.Length; i++)
            columns.TryAdd(header[i], i);

        // Splitting every row up front costs seconds on Action.csv while a run reads a few hundred
        // rows, so only row offsets are indexed here.
        var rows = new Dictionary<uint, int>();
        while (pos < text.Length)
        {
            if (text[pos] is '\r' or '\n')
            {
                pos++;
                continue;
            }
            var start = pos;
            rows[uint.Parse(text.AsSpan(start, text.IndexOf(',', start) - start), CultureInfo.InvariantCulture)] = start;
            SkipRecord(text, ref pos);
        }
        return new Sheet(name, text, columns, rows);
    });

    private static void SkipRecord(string text, ref int pos)
    {
        var quoted = false;
        for (; pos < text.Length; pos++)
        {
            if (text[pos] == '"') quoted = !quoted;
            else if (text[pos] == '\n' && !quoted) break;
        }
        pos++;
    }

    private static string[] ReadRecord(string text, ref int pos)
    {
        var fields = new List<string>();
        while (true)
        {
            if (pos < text.Length && text[pos] == '"')
            {
                var field = new StringBuilder();
                for (pos++; pos < text.Length; pos++)
                {
                    if (text[pos] != '"')
                        field.Append(text[pos]);
                    else if (pos + 1 < text.Length && text[pos + 1] == '"')
                        field.Append(text[++pos]);
                    else
                        break;
                }
                pos++;
                fields.Add(field.ToString());
            }
            else
            {
                var start = pos;
                while (pos < text.Length && text[pos] is not (',' or '\r' or '\n')) pos++;
                fields.Add(text[start..pos]);
            }

            if (pos < text.Length && text[pos] == ',')
            {
                pos++;
                continue;
            }
            if (pos < text.Length && text[pos] == '\r') pos++;
            if (pos < text.Length && text[pos] == '\n') pos++;
            return fields.ToArray();
        }
    }

    private sealed class Sheet(string name, string text, Dictionary<string, int> columns, Dictionary<uint, int> rows)
    {
        private readonly ConcurrentDictionary<uint, string[]> parsed = new();

        public SheetRow? Row(uint id)
            => rows.TryGetValue(id, out var start)
                ? new SheetRow(this, parsed.GetOrAdd(id, _ =>
                {
                    var pos = start;
                    return ReadRecord(text, ref pos);
                }))
                : null;

        public IEnumerable<uint> Ids => rows.Keys;

        public int Column(string column)
            => columns.TryGetValue(column, out var index) ? index : throw new KeyNotFoundException($"{name}.csv has no column '{column}'.");
    }

    private readonly struct SheetRow(Sheet sheet, string[] fields)
    {
        public string Text(string column) => fields[sheet.Column(column)];
        public uint UInt(string column) => uint.Parse(Text(column), CultureInfo.InvariantCulture);
        public byte Byte(string column) => byte.Parse(Text(column), CultureInfo.InvariantCulture);
        public sbyte SByte(string column) => sbyte.Parse(Text(column), CultureInfo.InvariantCulture);
        public ushort UShort(string column) => ushort.Parse(Text(column), CultureInfo.InvariantCulture);
        public float Float(string column) => float.Parse(Text(column), CultureInfo.InvariantCulture);
        public bool Bool(string column) => bool.Parse(Text(column));
        public ulong ULong(string column) => ulong.Parse(Text(column), CultureInfo.InvariantCulture);
        public byte[] BytesAfterTheId() => [.. fields.Skip(1).Select(field => byte.Parse(field, CultureInfo.InvariantCulture))];
    }
}
