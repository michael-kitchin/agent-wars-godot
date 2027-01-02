using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Records;

/// <summary>A frame of a match file as it is stored, not yet restored.</summary>
/// <remarks>
/// <para>Purpose: A match file's reader runs on the file's only writer, and restoring a frame takes tens of milliseconds, so a caller that reads many frames takes their bytes there and restores them elsewhere.</para>
/// <para>When to use: Read by <see cref="MatchRecordReader.PackedFrameAt"/> and restored on any thread.</para>
/// <para>Expected outcome: An immutable copy of one row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Payload">The compressed bytes.</param>
/// <param name="Version">The payload's version.</param>
public sealed record PackedFrame(byte[] Payload, int Version)
{
    /// <summary>Restores the state that the frame shows.</summary>
    /// <remarks>
    /// <para>Purpose: The second half of reading a frame.</para>
    /// <para>When to use: Once for each frame, on any thread.</para>
    /// <para>Expected outcome: The state, without the histories that the file keeps whole.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    public MatchState Restore(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        using System.Text.Json.JsonDocument document = RecordPayload.Document(Payload, Version);
        return StateFrames.Restore(document, map);
    }
}
