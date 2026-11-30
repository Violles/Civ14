using Content.Shared.Alert;
using Content.Shared.Examine;
using Content.Shared.Magic.Events;
using Content.Shared.Popups;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Medieval.Magic;

/// <summary>
/// Mana pool: regeneration, the HUD alert, and paying for spells.
/// Spending is predicted; regeneration and alerts run on the server only.
/// </summary>
public sealed class ManaSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ManaComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<ManaComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<ManaComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<ManaCostComponent, BeforeCastSpellEvent>(OnBeforeCast);
    }

    private void OnStartup(Entity<ManaComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.NextRegen = _timing.CurTime + ent.Comp.RegenInterval;
        UpdateAlert(ent.Owner, ent.Comp);
    }

    private void OnShutdown(Entity<ManaComponent> ent, ref ComponentShutdown args)
    {
        if (_net.IsServer)
            _alerts.ClearAlert(ent.Owner, ent.Comp.Alert);
    }

    private void OnExamined(Entity<ManaComponent> ent, ref ExaminedEvent args)
    {
        // Only you can feel your own mana.
        if (args.Examiner != ent.Owner)
            return;

        args.PushMarkup(Loc.GetString("medieval-mana-examine-self",
            ("mana", (int) ent.Comp.Mana),
            ("max", (int) ent.Comp.MaxMana)));
    }

    /// <summary>
    /// Raised by the magic system on the spell action before it is cast.
    /// Cancels the cast if the caster cannot pay, otherwise takes the mana.
    /// </summary>
    private void OnBeforeCast(Entity<ManaCostComponent> ent, ref BeforeCastSpellEvent args)
    {
        if (args.Cancelled)
            return;

        if (!TryComp<ManaComponent>(args.Performer, out var mana))
        {
            _popup.PopupClient(Loc.GetString("medieval-mana-no-gift"), args.Performer, args.Performer);
            args.Cancelled = true;
            return;
        }

        if (!TryUseMana((args.Performer, mana), ent.Comp.Cost))
        {
            _popup.PopupClient(Loc.GetString("medieval-mana-not-enough",
                    ("cost", (int) ent.Comp.Cost),
                    ("mana", (int) mana.Mana)),
                args.Performer,
                args.Performer);
            args.Cancelled = true;
        }
    }

    /// <summary>
    /// Spends mana if the entity has enough. Returns false and changes nothing otherwise.
    /// </summary>
    public bool TryUseMana(Entity<ManaComponent?> ent, float amount)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        if (ent.Comp.Mana < amount)
            return false;

        ent.Comp.Mana -= amount;
        Dirty(ent.Owner, ent.Comp);
        UpdateAlert(ent.Owner, ent.Comp);
        return true;
    }

    /// <summary>
    /// Restores (or with a negative amount drains) mana, clamped to [0, MaxMana].
    /// For potions, crystals, etc.
    /// </summary>
    public void ChangeMana(Entity<ManaComponent?> ent, float amount)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var newMana = Math.Clamp(ent.Comp.Mana + amount, 0f, ent.Comp.MaxMana);
        if (MathHelper.CloseTo(newMana, ent.Comp.Mana))
            return;

        ent.Comp.Mana = newMana;
        Dirty(ent.Owner, ent.Comp);
        UpdateAlert(ent.Owner, ent.Comp);
    }

    private void UpdateAlert(EntityUid uid, ManaComponent comp)
    {
        if (!_net.IsServer)
            return;

        var fraction = comp.MaxMana <= 0f ? 0f : comp.Mana / comp.MaxMana;
        var severity = (short) Math.Clamp((int) MathF.Round(fraction * 10f), 0, 10);

        if (severity == comp.LastSeverity)
            return;

        comp.LastSeverity = severity;
        _alerts.ShowAlert(uid, comp.Alert, severity);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_net.IsServer)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<ManaComponent>();
        while (query.MoveNext(out var uid, out var mana))
        {
            if (now < mana.NextRegen)
                continue;

            mana.NextRegen = now + mana.RegenInterval;

            if (mana.Mana >= mana.MaxMana)
                continue;

            ChangeMana((uid, mana), mana.RegenPerSecond * (float) mana.RegenInterval.TotalSeconds);
        }
    }
}
