using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Native.Interfaces;

// Gear is what its NpcEquip row dresses it in, laid out as a spawn packet has it; null for one with no such row.
public sealed record BNpcBaseRow(uint Id, float Scale, uint ModelChara, NpcAppearance? Gear = null);
