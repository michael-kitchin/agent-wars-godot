using System.Collections.Frozen;

namespace AgentWars.Core.Recordings;

/// <summary>The sentences that tell a player why a recording was refused.</summary>
/// <remarks>
/// <para>Purpose: Holds every sentence in one place, so no refusal can quote the file or its path.</para>
/// <para>When to use: By <see cref="RecordingException"/> and by the client's loading screen.</para>
/// <para>Expected outcome: Plain sentences with no text of the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordingMessages
{
    /// <summary>Gets the sentence of a problem that needs no name.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each problem to its fixed sentence.</para>
    /// <para>When to use: When a refusal is made or shown.</para>
    /// <para>Expected outcome: A sentence. The two map problems get the sentences for a map that is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The reason.</param>
    public static string For(RecordingProblem problem) => problem switch
    {
        RecordingProblem.CannotOpen => "The file could not be opened.",
        RecordingProblem.NotARecording => "This file is not an Agent Wars recording.",
        RecordingProblem.PortMatch => "This file is a match of the new Agent Wars. Only recordings of the Electron version can be watched.",
        RecordingProblem.NewerVersion => "This recording comes from a newer version of Agent Wars and cannot be read.",
        RecordingProblem.NoTurns => "This match has no recorded turns to replay yet.",
        RecordingProblem.InUse => "This recording is open in another program. Close it there and try again.",
        RecordingProblem.NotClosed => "This recording was not saved completely. Open it once in the Electron game, then try again.",
        RecordingProblem.TooLarge => "This recording is too large to watch.",
        RecordingProblem.MapNotInstalled => "This recording needs a map that is not installed.",
        RecordingProblem.MapDiffers => "This recording does not fit the installed map.",
        _ => "This recording is damaged and cannot be watched.",
    };

    /// <summary>Gets the port's own names of the maps.</summary>
    /// <remarks>
    /// <para>Purpose: Names a map in a sentence without reading any name from the file.</para>
    /// <para>When to use: By <see cref="MapNotInstalled"/> and <see cref="MapDiffers"/>.</para>
    /// <para>Expected outcome: A name for each of the 24 IDs of the map catalog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static FrozenDictionary<string, string> MapNames { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["global"] = "Global",
        ["western_europe"] = "Western Europe",
        ["southern_europe"] = "Southern Europe",
        ["northern_europe"] = "Northern Europe",
        ["eastern_europe"] = "Eastern Europe",
        ["northern_america"] = "Northern America",
        ["central_america"] = "Central America",
        ["caribbean"] = "Caribbean",
        ["south_america"] = "South America",
        ["maghreb"] = "Maghreb",
        ["libya_egypt_sudan"] = "Libya, Egypt, and Sudan",
        ["west_africa_coast"] = "West Africa Coast",
        ["middle_africa_north"] = "Middle Africa North",
        ["middle_africa_south"] = "Middle Africa South",
        ["horn_and_great_lakes"] = "Horn and Great Lakes",
        ["southern_east_africa"] = "Southern East Africa",
        ["southern_africa"] = "Southern Africa",
        ["western_asia_north"] = "Western Asia North",
        ["central_asia"] = "Central Asia",
        ["southern_asia_west"] = "Southern Asia West",
        ["southern_asia_east"] = "Southern Asia East",
        ["eastern_asia"] = "Eastern Asia",
        ["south_eastern_asia"] = "South-Eastern Asia",
        ["australia_new_zealand"] = "Australia and New Zealand",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Makes the sentence for a map that is not installed.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map by the port's name for it, and says nothing about a map that the port does not know.</para>
    /// <para>When to use: By the client, when the recording's map is not among the installed ones.</para>
    /// <para>Expected outcome: A sentence with the map's name, or the one for an unknown map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID of the file, which is never shown.</param>
    public static string MapNotInstalled(string? mapId) =>
        mapId is not null && MapNames.TryGetValue(mapId, out string? name)
            ? $"This recording needs the map {name}, which is not installed."
            : For(RecordingProblem.MapNotInstalled);

    /// <summary>Makes the sentence for a map that the recording does not fit.</summary>
    /// <remarks>
    /// <para>Purpose: Names the installed map.</para>
    /// <para>When to use: When a hex, a unit or a home of the recording is not on the loaded map.</para>
    /// <para>Expected outcome: A sentence with the map's name, or the plain one when the ID is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The ID of the installed map.</param>
    public static string MapDiffers(string? mapId) =>
        mapId is not null && MapNames.TryGetValue(mapId, out string? name)
            ? $"This recording does not fit the installed map {name}."
            : For(RecordingProblem.MapDiffers);
}
