using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Core.Recordings;

/// <summary>Reads the commanders of the seats of a recorded snapshot.</summary>
/// <remarks>
/// <para>Purpose: Takes each AI seat's model, effort, consultations, thinking time, cost and doctrine from the JSON elements of the snapshot, one by one and by name, so a value of the wrong kind never refuses the recording. Nothing is logged from these fields.</para>
/// <para>When to use: By <see cref="MatchRecording.Open"/> and by the code that builds the views.</para>
/// <para>Expected outcome: Values for the fields that are readable, and 0 or null for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RecordedCommanders
{
    /// <summary>Reads the commanders of the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: An AI seat with no commander object has no entry, as in the reference, where the commander line shows only for a seat with a commander.</para>
    /// <para>When to use: Once, when a recording is opened.</para>
    /// <para>Expected outcome: One entry for each AI seat whose commander is a JSON object, in seat order.</para>
    /// <para>Exceptions: None for these fields.</para>
    /// </remarks>
    /// <param name="names">The seats of the snapshot, already checked.</param>
    public static ImmutableArray<RecordedCommander> Read(RecordingNames names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var found = ImmutableArray.CreateBuilder<RecordedCommander>();
        foreach (SnapshotSeatJson seat in names.Seats)
        {
            if (!string.Equals(seat.Kind, "ai", StringComparison.Ordinal) || ObjectOf(seat) is not { } commander)
            {
                continue;
            }

            found.Add(new RecordedCommander(
                names.Seat(seat.SeatId),
                Text(commander, "modelId"),
                Text(commander, "reasoningEffort"),
                Cost(seat.CostUsd),
                Count(seat.ConsultationCount),
                Time(seat.ThinkTimeMs)));
        }

        return found.ToImmutable();
    }

    /// <summary>Reads the doctrine that a seat drew.</summary>
    /// <remarks>
    /// <para>Purpose: The standings of a finished match say what a Random commander drew.</para>
    /// <para>When to use: For each AI seat of a finished recording.</para>
    /// <para>Expected outcome: The choice and the doctrine, or null when the seat has no commander or either text is missing or unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the file.</param>
    public static SeatDoctrine? TryDoctrine(SnapshotSeatJson seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        if (!string.Equals(seat.Kind, "ai", StringComparison.Ordinal) || ObjectOf(seat) is not { } commander
            || Text(commander, "doctrineChoice") is not { } choice || Text(commander, "doctrine") is not { } doctrine)
        {
            return null;
        }

        try
        {
            return new SeatDoctrine(StoredText.ParseDoctrineChoice(choice), StoredText.ParseDoctrine(doctrine));
        }
        catch (MatchStorageException)
        {
            return null;
        }
    }

    /// <summary>Gives the commander object of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A commander that is not a JSON object counts as no commander.</para>
    /// <para>When to use: By <see cref="Read"/> and <see cref="TryDoctrine"/>.</para>
    /// <para>Expected outcome: The object, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the file.</param>
    private static JsonElement? ObjectOf(SnapshotSeatJson seat) => seat.Commander is { ValueKind: JsonValueKind.Object } commander ? commander : null;

    /// <summary>Reads a member of the commander that is a non-blank JSON string.</summary>
    /// <remarks>
    /// <para>Purpose: A member of any other kind, or a blank one, counts as missing.</para>
    /// <para>When to use: By <see cref="Read"/> and <see cref="TryDoctrine"/>.</para>
    /// <para>Expected outcome: The trimmed text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commander">The commander object.</param>
    /// <param name="name">The member's name.</param>
    private static string? Text(JsonElement? commander, string name) =>
        commander is { } element && element.TryGetProperty(name, out JsonElement member) && member.ValueKind == JsonValueKind.String && member.GetString()?.Trim() is { Length: > 0 } text ? text : null;

    /// <summary>Reads a cost.</summary>
    /// <remarks>
    /// <para>Purpose: The reference database's default for a missing or bad cost is 0.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: A finite number that is not negative, or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The element.</param>
    private static double Cost(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.Number } number && number.TryGetDouble(out double cost) && double.IsFinite(cost) && cost >= 0 ? cost : 0;

    /// <summary>Reads a consultation count.</summary>
    /// <remarks>
    /// <para>Purpose: Only a whole number in the range of an int counts.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The count, or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The element.</param>
    private static int Count(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.Number } number && number.TryGetInt32(out int count) && count >= 0 ? count : 0;

    /// <summary>Reads a thinking time in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: A time that a TimeSpan cannot hold counts as 0, because FromMilliseconds throws on an overflow.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The time, or zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The element.</param>
    private static TimeSpan Time(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.Number } number && number.TryGetDouble(out double ms) && double.IsFinite(ms) && ms >= 0 && ms < TimeSpan.MaxValue.TotalMilliseconds
            ? TimeSpan.FromMilliseconds(ms)
            : TimeSpan.Zero;
}
