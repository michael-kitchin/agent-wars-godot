using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Lines;

/// <summary>The lines over the ground of one map: borders, roads and railways.</summary>
/// <remarks>
/// <para>Purpose: Reads the packs that hold them and keeps the lines by kind. Nothing here is a rule of the game, so a pack that an older export lacks gives no lines of its kind and one log line, and the map still draws.</para>
/// <para>When to use: Once for a map, on a worker, next to the loading of its surface.</para>
/// <para>Expected outcome: Every line of the map's levels of detail, whole world for a border and the map's own area for roads and railways.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> naming the pack when one is damaged.</para>
/// </remarks>
public sealed class GroundLineData
{
    /// <summary>The lines of the map, in the order of the kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Everything the loader read.</para>
    /// <para>When to use: To cut the lines into tiles.</para>
    /// <para>Expected outcome: Lines of two or more points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<GroundLine> Lines { get; }

    /// <summary>Makes the data from lines.</summary>
    /// <remarks>
    /// <para>Purpose: The constructor for <see cref="Load"/> and for tests.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The lines kept as they come.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    public GroundLineData(ImmutableArray<GroundLine> lines) => Lines = lines;

    /// <summary>Gives the lines of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup by kind.</para>
    /// <para>When to use: In tests and tools.</para>
    /// <para>Expected outcome: The lines of the kind, which may be none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public IEnumerable<GroundLine> Of(GroundLineKind kind) => Lines.Where(line => line.Kind == kind);

    /// <summary>Loads the lines of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the border pack and the road and railway pack. The global map takes the coarse level of the country and state borders, and a region the fine level, as the reference's zoom bands do (the country level from zoom 7 and the state level from zoom 9 on a region).</para>
    /// <para>When to use: On a worker, once for a map.</para>
    /// <para>Expected outcome: The lines found. A pack that is not there gives none of its kinds and one log line.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming the pack when one is damaged.</para>
    /// </remarks>
    /// <param name="packFolder">The folder of the map packs.</param>
    /// <param name="mapId">The map's ID.</param>
    public static GroundLineData Load(string packFolder, string mapId)
    {
        bool global = string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal);
        ImmutableArray<GroundLine>.Builder lines = ImmutableArray.CreateBuilder<GroundLine>();
        string borders = Path.Combine(packFolder, "basemap", "vectors", "admin_borders.json.zip");
        if (File.Exists(borders))
        {
            BorderPack pack = VectorPackReader.Read(borders);
            AddBorders(lines, pack, "country", GroundLineKind.NationalBorder, global);
            AddBorders(lines, pack, "country_disputed", GroundLineKind.DisputedNationalBorder, global);
            AddBorders(lines, pack, "state", GroundLineKind.StateBorder, global);
            AddBorders(lines, pack, "state_disputed", GroundLineKind.DisputedStateBorder, global);
        }
        else
        {
            GameLog.Info("The border pack is not in the pack folder, so the map has no borders over the ground.");
        }

        string roadRail = global
            ? Path.Combine(packFolder, "terrain_res4_road_rail_vectors.json.zip")
            : Path.Combine(packFolder, "regions", mapId, "terrain_res_t_road_rail_vectors.json.zip");
        if (File.Exists(roadRail))
        {
            lines.AddRange(RoadRailReader.Read(roadRail));
        }
        else
        {
            GameLog.Info("The map {0} has no road and railway pack, so it has no roads or railways over the ground.", mapId);
        }

        return new GroundLineData(lines.ToImmutable());
    }

    /// <summary>Adds the lines of one border group.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the level of the group that the map uses: the one that serves the lowest zoom for the global map and the one that serves the highest for a region.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The group's lines appended, or nothing for a group with no levels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The list to add to.</param>
    /// <param name="pack">The border pack.</param>
    /// <param name="groupId">The group's id.</param>
    /// <param name="kind">The kind the group's lines have.</param>
    /// <param name="global">Whether the map is the global one.</param>
    private static void AddBorders(ImmutableArray<GroundLine>.Builder lines, BorderPack pack, string groupId, GroundLineKind kind, bool global)
    {
        BorderGroup group = pack.Groups.Single(candidate => string.Equals(candidate.Id, groupId, StringComparison.Ordinal));
        if (group.Lods.IsDefaultOrEmpty)
        {
            return;
        }

        BorderLod lod = global ? group.Lods.MinBy(candidate => candidate.MinZoom)! : group.Lods.MaxBy(candidate => candidate.MinZoom)!;
        lines.AddRange(lod.Lines.Select(points => new GroundLine(kind, points)));
    }
}
