namespace AnoMech.Core.Native.Interfaces;

// The Action-sheet columns the sim reads. Omen paths are the Omen sheet's raw Path (usually a bare
// name under vfx/omen/eff/); null when the action has none.
public sealed record ActionRow(
    uint Id,
    string Name,
    float CastSeconds,
    CastType CastType,
    byte EffectRange,
    byte XAxisModifier,
    string? OmenPath,
    string? OmenAltPath,
    uint ActionCategory,
    bool CanTargetSelf,
    bool CanTargetParty,
    sbyte AttackType,
    byte Aspect,
    // Aimed at a ground point: the server's ActionEffect then carries no animation target.
    bool TargetArea,
    bool IsPlayerAction,
    byte ClassJobLevel,
    uint ClassJobCategory)
{
    // The action this one combos from, 0 for none.
    public uint ComboFrom { get; init; }

    // Leaves a combo under way as it is.
    public bool PreservesCombo { get; init; }

    // What pressing it costs and how much of it (JobActions.CostGauges).
    public byte CostType { get; init; }
    public ushort Cost { get; init; }

    // Yalms between the hitboxes; -1 for as far as the job's own weapon reaches.
    public sbyte Range { get; init; }
    public float RecastSeconds { get; init; }
    // Before the traits that add some; 0 for an action without charges.
    public byte MaxCharges { get; init; }
}
