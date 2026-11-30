using Content.Shared._Medieval;
using Content.Shared.Construction.Prototypes;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared.Civ14.CivResearch;

public sealed partial class CivResearchSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IMapManager _mapManager = default!;
    [Dependency] private readonly ILogManager _logManager = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly INetManager _net = default!;
    private ISawmill _sawmill = default!;

    // Medieval: research window enforced on every map.
    private float _researchStart;
    private float _researchCap;
    /// <summary>
    /// Sets up the research system by subscribing to map creation events and initialising the research logger.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MapCreatedEvent>(OnMapCreated);
        _sawmill = _logManager.GetSawmill("research");

        Subs.CVar(_cfg, MedievalCVars.ResearchStart, v => _researchStart = v, true);
        Subs.CVar(_cfg, MedievalCVars.ResearchCap, v => _researchCap = v, true);
    }

    /// <summary>
    /// Returns the age (ResearchLevel / 100) of the map the entity stands on, or 0 if the map has no research.
    /// Mirrors the logic of the client construction menu.
    /// </summary>
    public int GetAge(EntityUid uid)
    {
        var mapUid = Transform(uid).MapUid;
        if (mapUid == null || !TryComp<CivResearchComponent>(mapUid, out var comp))
            return 0;

        return comp.GetCurrentAge();
    }

    /// <summary>
    /// Returns true if the map the entity stands on is a TDM map.
    /// </summary>
    public bool IsTDM(EntityUid uid)
    {
        var mapUid = Transform(uid).MapUid;
        return mapUid != null && TryComp<CivResearchComponent>(mapUid, out var comp) && comp.IsTDM;
    }

    /// <summary>
    /// Checks whether a construction recipe is available to <paramref name="user"/> in the current age.
    /// Same rules as the client construction menu: the age must be inside [AgeMin, AgeMax]
    /// and non-TDM recipes are blocked on TDM maps.
    /// </summary>
    public bool IsRecipeAvailable(ConstructionPrototype recipe, EntityUid user)
    {
        var age = GetAge(user);
        if (age < recipe.AgeMin || age > recipe.AgeMax)
            return false;

        if (!recipe.TDM && IsTDM(user))
            return false;

        return true;
    }

    /// <summary>
    /// Medieval: keeps the research level of a map inside [start, cap].
    /// Server-only; the component is networked so clients follow.
    /// </summary>
    private void ClampToMedieval(EntityUid mapUid, CivResearchComponent comp)
    {
        if (!_net.IsServer)
            return;

        var cap = MathF.Max(_researchCap, _researchStart);
        var changed = false;

        if (comp.MaxResearch > cap)
        {
            comp.MaxResearch = cap;
            changed = true;
        }

        if (comp.ResearchLevel < _researchStart)
        {
            comp.ResearchLevel = _researchStart;
            changed = true;
        }

        if (comp.ResearchLevel > comp.MaxResearch)
        {
            comp.ResearchLevel = comp.MaxResearch;
            changed = true;
        }

        if (changed)
            Dirty(mapUid, comp);
    }

    /// <summary>
    /// Ensures that a CivResearchComponent is attached to the entity representing a newly created map.
    /// </summary>
    /// <param name="ev">The event containing information about the newly created map.</param>
    private void OnMapCreated(MapCreatedEvent ev)
    {
        var mapUid = _mapManager.GetMapEntityId(ev.MapId);
        EnsureComp<CivResearchComponent>(mapUid);
        _sawmill.Info($"Ensured ResearchComponent on new map {ev.MapId} (Entity: {mapUid})");
    }

    /// <summary>
    /// Advances research progression on all active maps by incrementing their research level if research is enabled and not yet at the maximum.
    /// </summary>
    /// <param name="frameTime">Elapsed time since the last update, in seconds.</param>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Iterate through all active maps
        foreach (var mapId in _mapManager.GetAllMapIds())
        {
            // Get the entity UID associated with the map
            var mapUid = _mapManager.GetMapEntityId(mapId);

            // Try to get the ResearchComponent from the map's entity UID
            if (TryComp<CivResearchComponent>(mapUid, out var comp))
            {
                ClampToMedieval(mapUid, comp);

                // Now run your logic
                if (!comp.ResearchEnabled)
                    continue;

                // Use frameTime for frame-rate independent accumulation
                // comp.ResearchLevel += comp.ResearchSpeed * frameTime * Timing.TickRate; // More robust way
                // Or keep the original logic if ResearchSpeed is per-tick
                if (comp.ResearchLevel >= comp.MaxResearch)
                {
                    continue;
                }
                comp.ResearchLevel += comp.ResearchSpeed;

                // Mark component dirty if necessary (often handled automatically for networked components)
                Dirty(mapUid, comp);
            }
        }
    }
}
