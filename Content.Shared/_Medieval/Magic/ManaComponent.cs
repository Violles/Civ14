using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Medieval.Magic;

/// <summary>
/// Personal pool of mana. Every player character gets one on spawn.
/// Spells with a <see cref="ManaCostComponent"/> draw from it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
[Access(typeof(ManaSystem))]
public sealed partial class ManaComponent : Component
{
    /// <summary>
    /// Current mana.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Mana = 50f;

    /// <summary>
    /// Mana cap.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float MaxMana = 100f;

    /// <summary>
    /// Mana restored per second. 0.5 means an empty pool refills in a bit over three minutes.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float RegenPerSecond = 0.5f;

    /// <summary>
    /// How often regeneration is applied.
    /// </summary>
    [DataField]
    public TimeSpan RegenInterval = TimeSpan.FromSeconds(1);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextRegen;

    /// <summary>
    /// Alert used to show the mana bar.
    /// </summary>
    [DataField]
    public ProtoId<AlertPrototype> Alert = "Mana";

    /// <summary>
    /// Last alert severity sent, so we only update the alert when the bar visibly changes.
    /// </summary>
    [ViewVariables]
    public short LastSeverity = -1;
}
