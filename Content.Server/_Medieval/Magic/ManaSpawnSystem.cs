using Content.Shared._Medieval.Magic;
using Content.Shared.GameTicking;

namespace Content.Server._Medieval.Magic;

/// <summary>
/// Gives every spawned player character a mana pool. Spells still have to be learned from spellbooks.
/// </summary>
public sealed class ManaSpawnSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawn);
    }

    private void OnPlayerSpawn(PlayerSpawnCompleteEvent ev)
    {
        EnsureComp<ManaComponent>(ev.Mob);
    }
}
