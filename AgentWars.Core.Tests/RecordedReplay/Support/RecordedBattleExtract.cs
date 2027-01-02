using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.RecordedReplay.Support;

/// <summary>Puts the facts of a recorded battle's extract back into the shape that the Electron game stored.</summary>
/// <remarks>
/// <para>Purpose: The committed extracts hold game facts only, so a test builds the recorded JSON around them and reads it with the code that reads a recording.</para>
/// <para>When to use: In tests of the battle reader.</para>
/// <para>Expected outcome: The board and the playback of each beat.</para>
/// <para>Exceptions: <see cref="RecordingException"/> when the reader refuses the extract.</para>
/// </remarks>
internal static class RecordedBattleExtract
{
    /// <summary>The Electron game's names of the seats.</summary>
    /// <remarks>
    /// <para>Purpose: The units of an extract name their owners so.</para>
    /// <para>When to use: By <see cref="Names"/>.</para>
    /// <para>Expected outcome: The person's seat first, in the seats' order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Seats = ["human", "opponent", "opponent2", "opponent3", "opponent4", "opponent5"];

    /// <summary>Gets the seats of the extracted matches.</summary>
    /// <remarks>
    /// <para>Purpose: The extracts hold no seat rows.</para>
    /// <para>When to use: For every battle.</para>
    /// <para>Expected outcome: One person and five AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RecordingNames Names() =>
        RecordingNames.From(Unpack<List<SnapshotSeatJson>>(new JsonArray([.. Seats.Select((seat, index) =>
            (JsonNode?)new JsonObject { ["seatId"] = seat, ["seatOrder"] = index + 1, ["kind"] = index == 0 ? "human" : "ai" })])));

    /// <summary>Reads the board of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The start's snapshot with the units and the facts of a later beat put in.</para>
    /// <para>When to use: For each beat of an extract.</para>
    /// <para>Expected outcome: The board that the reader makes of it.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the reader refuses it.</para>
    /// </remarks>
    /// <param name="start">The exported snapshot of the battle's first beat.</param>
    /// <param name="after">What changed, or null for the first beat.</param>
    /// <param name="map">The map.</param>
    public static BattleView Board(JsonElement start, JsonElement? after, GameMap map)
    {
        JsonObject session = JsonNode.Parse(start.GetRawText())!.AsObject();
        if (after is { } changes)
        {
            foreach (JsonProperty property in changes.EnumerateObject())
            {
                session[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }
        }

        foreach (string key in new[] { "tacticalTerrainKindByH3", "tacticalFortificationOwnerByH3", "initialPlacedSubUnitCountByParentId", "tacticalRoadSidesByH3", "tacticalRailSidesByH3" })
        {
            if (session[key] is JsonArray pairs)
            {
                session[key] = new JsonObject(pairs.Select(pair => KeyValuePair.Create((string)pair![0]!, Value(key, pair[1]!))));
            }
        }

        foreach (string key in new[] { "tacticalIsSeaportByH3", "tacticalIsAirportByH3", "tacticalIsUrbanByH3", "tacticalIsRubbleByH3" })
        {
            if (session[key] is JsonArray cells)
            {
                session[key] = new JsonObject(cells.Select(cell => KeyValuePair.Create((string)cell!, (JsonNode?)JsonValue.Create(true))));
            }
        }

        session["subUnits"] = new JsonArray([.. session["subUnits"]!.AsArray().Select(row => (JsonNode?)Unit(row!.AsArray()))]);
        return RecordedBattleViews.Build(Unpack<BattleSessionJson>(session), Names(), map);
    }

    /// <summary>Reads the playback of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The extract's moves and shot lines in the Electron game's names.</para>
    /// <para>When to use: For each beat of an extract.</para>
    /// <para>Expected outcome: The playback that the reader makes of it.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the reader refuses it.</para>
    /// </remarks>
    /// <param name="beat">The beat of the extract.</param>
    /// <param name="before">The board before it.</param>
    /// <param name="map">The map.</param>
    public static BeatPlayback Playback(JsonElement beat, BattleView before, GameMap map)
    {
        var playback = new JsonObject
        {
            ["humanMoves"] = Moves(beat.GetProperty("humanMoves")),
            ["opponentMoves"] = Moves(beat.GetProperty("moves")),
            ["rangedResolutionShotLines"] = new JsonArray([.. beat.GetProperty("shots").EnumerateArray().Select(shot =>
                (JsonNode?)new JsonObject { ["fromH3Index"] = shot[0].GetString(), ["toH3Index"] = shot[1].GetString(), ["lineStyle"] = shot[2].GetString() })]),
        };
        return RecordedBeatPlaybacks.Build(Unpack<BeatPlaybackJson>(playback), before, Names(), map);
    }

    /// <summary>Names the fields of an extract's moves.</summary>
    /// <remarks>
    /// <para>Purpose: The extract stores a move as a short array.</para>
    /// <para>When to use: By <see cref="Playback"/>.</para>
    /// <para>Expected outcome: The moves in the recorded shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonArray Moves(JsonElement moves) =>
        new([.. moves.EnumerateArray().Select(move => (JsonNode?)new JsonObject
        {
            ["unitId"] = move[0].GetString(),
            ["fromH3Index"] = move[1].GetString(),
            ["toH3Index"] = move[2].GetString(),
            ["pathH3Indexes"] = JsonNode.Parse(move[3].GetRawText()),
        })]);

    /// <summary>Turns one value of a table by cell back.</summary>
    /// <remarks>
    /// <para>Purpose: The extract stores the sides of a road as a text of 0 and 1.</para>
    /// <para>When to use: By <see cref="Board"/>.</para>
    /// <para>Expected outcome: A list of flags for roads and railways, and a copy of the value for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonNode? Value(string key, JsonNode value) =>
        key is "tacticalRoadSidesByH3" or "tacticalRailSidesByH3"
            ? new JsonArray([.. ((string)value!).Select(side => (JsonNode?)JsonValue.Create(side == '1'))])
            : value.DeepClone();

    /// <summary>Names the fields of an extract's unit.</summary>
    /// <remarks>
    /// <para>Purpose: The extract stores a unit as a short array.</para>
    /// <para>When to use: By <see cref="Board"/>.</para>
    /// <para>Expected outcome: The unit in the recorded shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject Unit(JsonArray row) => new()
    {
        ["id"] = row[0]!.DeepClone(),
        ["player"] = row[2]!.DeepClone(),
        ["unitType"] = row[3]!.DeepClone(),
        ["h3Index"] = row[4]!.DeepClone(),
        ["embarkedOnSubUnitId"] = row[5]?.DeepClone(),
        ["isMercenary"] = row[6] is JsonValue flag && (flag.TryGetValue(out bool set) ? set : flag.GetValue<int>() != 0),
    };

    /// <summary>Packs JSON as the Electron game does and reads it back.</summary>
    /// <remarks>
    /// <para>Purpose: The reader's own code must take the value.</para>
    /// <para>When to use: For every part of an extract.</para>
    /// <para>Expected outcome: The value that the reader sees.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the JSON does not fit the type.</para>
    /// </remarks>
    private static T Unpack<T>(JsonNode node)
        where T : class => RecordingRows.Unpack<T>(new PackedRow(1, RecordingBuilder.Pack(node)));
}
