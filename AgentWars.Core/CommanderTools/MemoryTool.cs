using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;

namespace AgentWars.Core.CommanderTools;

/// <summary>The memory_read tool.</summary>
/// <remarks>
/// <para>Purpose: Lets a commander read the notes it kept in earlier consultations.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: An answer object, which is an error object for a bad call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MemoryTool
{
    /// <summary>Answers a call of memory_read.</summary>
    /// <remarks>
    /// <para>Purpose: Reads by key, by tags, by tier, or all notes, in the order of their keys.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a memory_read call");
        string? tier = ToolArguments.Text(arguments, "tier");
        MemoryTier? wanted = tier switch
        {
            "persistent" => MemoryTier.Persistent,
            "stored" => MemoryTier.Stored,
            _ => null,
        };
        IReadOnlyList<JsonNode?>? tags = ToolArguments.Find(arguments, "tags") is JsonArray list ? [.. list] : null;
        var entries = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Entries;
        return MemoryBook.Read(entries, ToolArguments.Text(arguments, "key"), tags, wanted, ToolArguments.IsTrue(arguments, "all"));
    }
}
