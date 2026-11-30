using Content.Shared.Damage;
using Content.Shared.Magic.Events;
using Robust.Shared.Network;

namespace Content.Shared._Medieval.Magic;

/// <summary>
/// Spells that the stock SS14 magic system does not provide.
/// </summary>
public sealed class MedievalSpellSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HealSpellEvent>(OnHealSpell);
    }

    private void OnHealSpell(HealSpellEvent args)
    {
        if (args.Handled)
            return;

        if (!HasComp<DamageableComponent>(args.Target))
            return;

        // Same pre-cast check the stock spells use: this is where mana is paid.
        var before = new BeforeCastSpellEvent(args.Performer);
        RaiseLocalEvent(args.Action, ref before);
        if (before.Cancelled)
            return;

        args.Handled = true;

        if (!string.IsNullOrWhiteSpace(args.Speech))
        {
            var speak = new SpeakSpellEvent(args.Performer, args.Speech);
            RaiseLocalEvent(ref speak);
        }

        // Damage changes are not predicted here; the server applies them and syncs the result.
        if (!_net.IsServer)
            return;

        _damageable.TryChangeDamage(args.Target, args.Healing, true, origin: args.Performer, canSever: false);
    }
}
