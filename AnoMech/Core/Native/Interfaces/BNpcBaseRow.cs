using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Native.Interfaces;

// Looks is the weapons and gear its NpcEquip row gives it and the body its BNpcCustomize row does, as a spawn packet has
// them, which is where the client takes them from; null for one with neither row.
public sealed record BNpcBaseRow(uint Id, float Scale, uint ModelChara, NpcAppearance? Looks = null);
