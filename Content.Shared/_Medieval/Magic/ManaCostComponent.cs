using Robust.Shared.GameStates;

namespace Content.Shared._Medieval.Magic;

/// <summary>
/// Put on a spell action entity. Casting it costs <see cref="Cost"/> mana from the caster's
/// <see cref="ManaComponent"/>; casters without enough mana (or without a mana pool) cannot cast it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ManaCostComponent : Component
{
    [DataField(required: true)]
    public float Cost;
}
