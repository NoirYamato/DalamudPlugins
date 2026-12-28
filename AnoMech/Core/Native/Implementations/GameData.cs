using System;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Lumina.Excel;
using LuminaAction = Lumina.Excel.Sheets.Action;
using LuminaBNpcBase = Lumina.Excel.Sheets.BNpcBase;
using LuminaBNpcName = Lumina.Excel.Sheets.BNpcName;
using LuminaCharaMakeCustomize = Lumina.Excel.Sheets.CharaMakeCustomize;
using LuminaCharaMakeType = Lumina.Excel.Sheets.CharaMakeType;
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
            row.ClassJobCategory.RowId)
        {
            ComboFrom = row.ActionCombo.RowId,
            PreservesCombo = row.PreservesCombo,
            CostType = (byte)row.PrimaryCostType,
            Cost = row.PrimaryCostValue,
            Range = row.Range,
            RecastSeconds = row.Recast100ms / 10f,
            MaxCharges = row.MaxCharges,
        };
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
            ? new BNpcBaseRow(bnpcBaseId, row.Scale, row.ModelChara.RowId, Looks(row))
            : null;

    private static NpcAppearance? Looks(LuminaBNpcBase npc)
    {
        var gear = npc.NpcEquip.ValueNullable is { RowId: not 0 } equip ? Gear(equip) : null;
        return Body(npc.BNpcCustomize.RowId) is { } body ? (gear ?? new NpcAppearance()) with { Customize = body } : gear;
    }

    // A weapon's stain goes above its variant, any other piece's above its own.
    private static NpcAppearance Gear(LuminaNpcEquip equip)
    {
        return new NpcAppearance(
            MainHand: equip.ModelMainHand | (ulong)equip.DyeMainHand.RowId << 48,
            OffHand: equip.ModelOffHand | (ulong)equip.DyeOffHand.RowId << 48,
            Equipment:
            [
                Dyed(equip.ModelHead, equip.DyeHead.RowId), Dyed(equip.ModelBody, equip.DyeBody.RowId), Dyed(equip.ModelHands, equip.DyeHands.RowId),
                Dyed(equip.ModelLegs, equip.DyeLegs.RowId), Dyed(equip.ModelFeet, equip.DyeFeet.RowId), Dyed(equip.ModelEars, equip.DyeEars.RowId),
                Dyed(equip.ModelNeck, equip.DyeNeck.RowId), Dyed(equip.ModelWrists, equip.DyeWrists.RowId),
                Dyed(equip.ModelRightRing, equip.DyeRightRing.RowId), Dyed(equip.ModelLeftRing, equip.DyeLeftRing.RowId),
            ]);

        static uint Dyed(uint model, uint stain) => model | stain << 24;
    }

    private const int CustomizeColumns = 26;

    // BNpcCustomize's columns are the customize bytes, in the packet's order.
    private static byte[]? Body(uint customizeId)
    {
        if (customizeId == 0 || !Plugin.DataManager.GetExcelSheet<RawRow>(name: "BNpcCustomize").TryGetRow(customizeId, out var row)) return null;
        var body = new byte[CustomizeColumns];
        for (var i = 0; i < CustomizeColumns; i++) body[i] = row.ReadUInt8Column(i);
        return body;
    }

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
            ? new ContentFinderConditionRow(contentFinderConditionId, row.ClassJobLevelSync, row.Image)
            : null;

    // Menu 0 is a place no menu fills.
    public CharaMakeTypeRow? CharaMakeType(uint charaMakeTypeId)
        => Plugin.DataManager.GetExcelSheet<LuminaCharaMakeType>().TryGetRow(charaMakeTypeId, out var row)
            ? new CharaMakeTypeRow(charaMakeTypeId, (byte)row.Race.RowId, (byte)row.Tribe.RowId, (byte)row.Gender,
                [.. row.CharaMakeStruct.Where(menu => menu.Menu.RowId != 0).Select(menu => new CharaMakeMenu(
                    menu.Customize, (CharaMakeMenuType)menu.SubMenuType, menu.SubMenuNum, [.. menu.SubMenuParam], [.. menu.SubMenuGraphic]))])
            : null;

    public byte? CharaMakeFeature(uint charaMakeCustomizeId)
        => Plugin.DataManager.GetExcelSheet<LuminaCharaMakeCustomize>().TryGetRow(charaMakeCustomizeId, out var row) ? row.FeatureID : null;

    // A bool column per ClassJob row, in row order, after Name.
    public bool ClassJobCategoryIncludes(uint classJobCategoryId, byte classJob)
        => Plugin.DataManager.GetExcelSheet<RawRow>(name: "ClassJobCategory").TryGetRow(classJobCategoryId, out var row)
           && row.ReadBoolColumn(classJob + 1);

    public string? BNpcName(uint nameId)
        => Plugin.DataManager.GetExcelSheet<LuminaBNpcName>().TryGetRow(nameId, out var row) ? NonEmpty(row.Singular.ExtractText()) : null;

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
