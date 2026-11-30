using Robust.Shared.Configuration;

namespace Content.Shared._Medieval;

/// <summary>
/// CVars specific to the medieval build of Civ14.
/// </summary>
[CVarDefs]
public sealed class MedievalCVars
{
    /// <summary>
    /// Research level every map is raised to at round start. Ages are ResearchLevel / 100,
    /// so 200 means the round begins in age 2 (medieval).
    /// </summary>
    public static readonly CVarDef<float> ResearchStart =
        CVarDef.Create("medieval.research_start", 200f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Research level no map is allowed to exceed. 299 keeps everything inside age 2.
    /// Set to 800 to restore the stock Civ14 progression.
    /// </summary>
    public static readonly CVarDef<float> ResearchCap =
        CVarDef.Create("medieval.research_cap", 299f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// If true, the server refuses construction recipes outside the current age
    /// (stock Civ14 only hides them in the client menu).
    /// </summary>
    public static readonly CVarDef<bool> EnforceAgeServerSide =
        CVarDef.Create("medieval.enforce_age", true, CVar.SERVER);
}
