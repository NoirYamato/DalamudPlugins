using System;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Lumina.Excel;
using LuminaAction = Lumina.Excel.Sheets.Action;
using LuminaBNpcBase = Lumina.Excel.Sheets.BNpcBase;
using LuminaBNpcName = Lumina.Excel.Sheets.BNpcName;
using LuminaClassJob = Lumina.Excel.Sheets.ClassJob;
using LuminaKnockback = Lumina.Excel.Sheets.Knockback;
using LuminaModelChara = Lumina.Excel.Sheets.ModelChara;
using LuminaModelScale = Lumina.Excel.Sheets.ModelScale;
using LuminaModelSkeleton = Lumina.Excel.Sheets.ModelSkeleton;
using LuminaNpcEquip = Lumina.Excel.Sheets.NpcEquip;
using LuminaStatus = Lumina.Excel.Sheets.Status;
using LuminaTerritoryType = Lumina.Excel.Sheets.TerritoryType;
using LuminaTransformation = Lumina.Excel.Sheets.Transformation;
using LuminaContentFinderCondition = Lumina.Excel.Sheets.ContentFinderCondition;
using LuminaWeather = Lumina.Excel.Sheets.Weather;

namespace AnoMech.Core.Native.Implementations;

internal sealed class GameData : IGameData
{
    public ActionRow? Action(uint actionId)
    {
        if (!Plugin.DataManager.GetExcelSheet<LuminaAction>().TryGetRow(actionId, out var row)) return null;
        return new ActionRow(
            actionId,
            row.Name.ExtractText(),
            row.Cast100ms / 10f,
            (CastType)row.CastType,
            row.EffectRange,
            row.XAxisModifier,
            row.Omen.ValueNullable is { RowId: not 0 } omen ? omen.Path.ToString() : null,
            row.OmenAlt.ValueNullable is { RowId: not 0 } omenAlt ? omenAlt.Path.ToString() : null,
            row.ActionCategory.RowId,
            row.CanTargetSelf,
            row.CanTargetParty,
            (sbyte)row.AttackType.RowId,
            row.Aspect,
            row.TargetArea,
            row.IsPlayerAction,
            row.ClassJobLevel,
            row.ClassJobCategory.RowId);
    }

    public KnockbackRow? Knockback(uint knockbackId)
        => Plugin.DataManager.GetExcelSheet<LuminaKnockback>().TryGetRow(knockbackId, out var row)
            ? new KnockbackRow(knockbackId, row.Distance, row.Speed, row.Direction)
            : null;

    public ClassJobRow? ClassJob(uint classJobId)
        => Plugin.DataManager.GetExcelSheet<LuminaClassJob>().TryGetRow(classJobId, out var row)
            ? new ClassJobRow(classJobId, row.LimitBreak1.RowId, row.LimitBreak2.RowId, row.LimitBreak3.RowId)
            : null;

    public BNpcBaseRow? BNpcBase(uint bnpcBaseId)
        => Plugin.DataManager.GetExcelSheet<LuminaBNpcBase>().TryGetRow(bnpcBaseId, out var row)
            ? new BNpcBaseRow(bnpcBaseId, row.Scale, row.ModelChara.RowId, row.NpcEquip.ValueNullable is { RowId: not 0 } equip ? Gear(equip) : null)
            : null;

    // A weapon's stain goes above its variant, any other piece's above its own.
    private static NpcAppearance Gear(LuminaNpcEquip equip) => new(
        MainHand: equip.ModelMainHand | (ulong)equip.DyeMainHand.RowId << 48,
        OffHand: equip.ModelOffHand | (ulong)equip.DyeOffHand.RowId << 48,
        Equipment:
        [
            equip.ModelHead | equip.DyeHead.RowId << 24, equip.ModelBody | equip.DyeBody.RowId << 24, equip.ModelHands | equip.DyeHands.RowId << 24,
            equip.ModelLegs | equip.DyeLegs.RowId << 24, equip.ModelFeet | equip.DyeFeet.RowId << 24, equip.ModelEars, equip.ModelNeck,
            equip.ModelWrists, equip.ModelRightRing, equip.ModelLeftRing,
        ]);

    public ModelCharaRow? ModelChara(uint modelCharaId)
        => Plugin.DataManager.GetExcelSheet<LuminaModelChara>().TryGetRow(modelCharaId, out var row)
            ? new ModelCharaRow(modelCharaId, row.Type, row.Model, row.Unknown0)
            : null;

    public ModelSkeletonRow? ModelSkeleton(uint skeletonId)
        => Plugin.DataManager.GetExcelSheet<LuminaModelSkeleton>().TryGetRow(skeletonId, out var row)
            ? new ModelSkeletonRow(skeletonId, row.Radius)
            : null;

    // Lumina names the ExclusionGroup column Unknown0.
    public StatusRow? Status(ushort statusId)
        => Plugin.DataManager.GetExcelSheet<LuminaStatus>().TryGetRow(statusId, out var row)
            ? new StatusRow(statusId, row.Name.ExtractText(), row.LockMovement, row.LockActions, row.LockControl, row.MaxStacks, row.ParamEffect,
                row.CanDispel, row.Unknown0, row.Transfiguration)
            : null;

    public TransformationRow? Transformation(uint transformationId)
        => Plugin.DataManager.GetExcelSheet<LuminaTransformation>().TryGetRow(transformationId, out var row)
            ? new TransformationRow(transformationId, row.BNpcName.RowId)
            : null;

    public TerritoryTypeRow? TerritoryType(uint territoryId)
        => Plugin.DataManager.GetExcelSheet<LuminaTerritoryType>().TryGetRow(territoryId, out var row)
            ? new TerritoryTypeRow(territoryId, row.ContentFinderCondition.RowId)
            : null;

    public ContentFinderConditionRow? ContentFinderCondition(uint contentFinderConditionId)
        => Plugin.DataManager.GetExcelSheet<LuminaContentFinderCondition>().TryGetRow(contentFinderConditionId, out var row)
            ? new ContentFinderConditionRow(contentFinderConditionId, row.ClassJobLevelSync)
            : null;

    // A bool column per ClassJob row, in row order, after Name.
    public bool ClassJobCategoryIncludes(uint classJobCategoryId, byte classJob)
        => Plugin.DataManager.GetExcelSheet<RawRow>(name: "ClassJobCategory").TryGetRow(classJobCategoryId, out var row)
           && row.ReadBoolColumn(classJob + 1);

    public string? BNpcName(uint nameId)
        => Plugin.DataManager.GetExcelSheet<LuminaBNpcName>().TryGetRow(nameId, out var row) ? NonEmpty(row.Singular.ExtractText()) : null;

    private const int CustomizeColumns = 26;

    // BNpcCustomize's columns are the customize bytes, in the packet's order.
    public NpcAppearance? BNpcLooks(uint bnpcBaseId)
    {
        if (!Plugin.DataManager.GetExcelSheet<LuminaBNpcBase>().TryGetRow(bnpcBaseId, out var npc)) return null;
        if (!Plugin.DataManager.GetExcelSheet<RawRow>(name: "BNpcCustomize").TryGetRow(npc.BNpcCustomize.RowId, out var body)) return null;
        if (npc.BNpcCustomize.RowId == 0 || npc.NpcEquip.ValueNullable is not { } gear) return null;
        var customize = new byte[CustomizeColumns];
        for (var i = 0; i < CustomizeColumns; i++) customize[i] = body.ReadUInt8Column(i);
        return new NpcAppearance(gear.ModelMainHand, gear.ModelOffHand,
        [
            Dyed(gear.ModelHead, gear.DyeHead.RowId), Dyed(gear.ModelBody, gear.DyeBody.RowId), Dyed(gear.ModelHands, gear.DyeHands.RowId),
            Dyed(gear.ModelLegs, gear.DyeLegs.RowId), Dyed(gear.ModelFeet, gear.DyeFeet.RowId), Dyed(gear.ModelEars, gear.DyeEars.RowId),
            Dyed(gear.ModelNeck, gear.DyeNeck.RowId), Dyed(gear.ModelWrists, gear.DyeWrists.RowId),
            Dyed(gear.ModelRightRing, gear.DyeRightRing.RowId), Dyed(gear.ModelLeftRing, gear.DyeLeftRing.RowId),
        ], customize);

        static uint Dyed(uint model, uint stain) => model | stain << 24;
    }

    // Lumina names the sheet's one column Unknown0.
    public byte? ModelScaleRow(float scale)
    {
        foreach (var row in Plugin.DataManager.GetExcelSheet<LuminaModelScale>())
            if (row.RowId is > 0 and <= byte.MaxValue && MathF.Abs(row.Unknown0 - scale) < 0.001f)
                return (byte)row.RowId;
        return null;
    }

    public bool WeatherExists(byte weatherId) => Plugin.DataManager.GetExcelSheet<LuminaWeather>().HasRow(weatherId);

    public bool FileExists(string path) => Plugin.DataManager.FileExists(path);

    private static string? NonEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;
}
