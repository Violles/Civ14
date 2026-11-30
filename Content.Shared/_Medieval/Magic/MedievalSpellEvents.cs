using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Magic;

namespace Content.Shared._Medieval.Magic;

/// <summary>
/// Targeted healing spell. Heals <see cref="Healing"/> on the target (negative values heal).
/// </summary>
public sealed partial class HealSpellEvent : EntityTargetActionEvent, ISpeakSpell
{
    [DataField(required: true)]
    public DamageSpecifier Healing = default!;

    [DataField]
    public string? Speech { get; private set; }
}
