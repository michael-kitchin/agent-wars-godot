using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Stores what a reply asked the host to remember: event subscriptions and memory updates.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyParsedCallbackSubscriptions.ts</c> and <c>applyParsedMemoryUpdates.ts</c> for a world map consultation.</para>
/// <para>When to use: When the final reply of a consultation is applied.</para>
/// <para>Expected outcome: The seat's memory in the workspace holds the change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplyStorage
{
    /// <summary>The settings that write a subscription's parameters as text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference stores parameters as JSON text without escaping quotes, angle brackets and similar characters, so the stored text matches it and reads well in a briefing.</para>
    /// <para>When to use: When a subscription is stored.</para>
    /// <para>Expected outcome: Relaxed escaping, with every other setting at its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions ParameterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Replaces the seat's event subscriptions with the reply's.</summary>
    /// <remarks>
    /// <para>Purpose: A reply with no subscriptions clears the old ones, so a commander never keeps a subscription it did not repeat.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The number of subscriptions stored. Each is stamped with the current turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="callbacks">The subscriptions the reply gave.</param>
    public static int ApplyCallbacks(ConsultWorkspace workspace, ImmutableArray<ParsedCallback> callbacks)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        int turn = workspace.State.TurnNumber;
        ImmutableArray<CallbackSubscription> stored = [.. callbacks.Select(callback => new CallbackSubscription(callback.Event, callback.Params.ToJsonString(ParameterOptions), turn))];
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { Callbacks = stored } }));
        return stored.Length;
    }

    /// <summary>Applies the memory writes and deletes of a reply, in order.</summary>
    /// <remarks>
    /// <para>Purpose: A write needs a tier. A refused update gives a reason naming its key, and the rest still apply. In a battle, or with the memory group off, none is applied and one reason is given.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The number applied and the reasons for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="updates">The updates the reply gave.</param>
    /// <param name="tactical">True in a battle.</param>
    /// <param name="memoryEnabled">True when the memory tool group is on.</param>
    public static (int Applied, ImmutableArray<string> Drops) ApplyMemory(ConsultWorkspace workspace, ImmutableArray<MemoryUpdate> updates, bool tactical, bool memoryEnabled)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (updates.IsDefaultOrEmpty)
        {
            return (0, []);
        }

        if (tactical)
        {
            return (0, ["memoryUpdates dropped: not accepted in battle"]);
        }

        if (!memoryEnabled)
        {
            return (0, ["memoryUpdates dropped: memory tool group is disabled."]);
        }

        int applied = 0;
        ImmutableArray<string>.Builder drops = ImmutableArray.CreateBuilder<string>();
        foreach (MemoryUpdate update in updates)
        {
            string? error = null;
            if (!update.Write)
            {
                workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => Change(seat, MemoryWrites.Delete(seat.Memory.Entries, update.Key), out error)));
            }
            else if (update.Tier is not ("persistent" or "stored"))
            {
                error = "write requires tier";
                drops.Add($"Memory {update.Key}: {error}");
                continue;
            }
            else
            {
                MemoryTier tier = update.Tier == "persistent" ? MemoryTier.Persistent : MemoryTier.Stored;
                workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => Change(seat, MemoryWrites.Write(seat.Memory.Entries, update.Key, update.Content, tier, state.TurnNumber), out error)));
            }

            if (error is null)
            {
                applied++;
            }
            else
            {
                drops.Add($"Memory {update.Key}: {error}");
            }
        }

        return (applied, drops.ToImmutable());
    }

    /// <summary>Puts the entries of a memory write into a seat and reports the write's error.</summary>
    /// <remarks>
    /// <para>Purpose: Memory writes return the new entries together with an error, and the error must leave the state change so the caller can report it.</para>
    /// <para>When to use: Inside the state change that stores or deletes a memory entry.</para>
    /// <para>Expected outcome: The seat with its memory entries replaced by the result's entries, which are the old ones when the write failed. <paramref name="error"/> holds the result's error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat being changed.</param>
    /// <param name="result">The new entries and the error of the write, which is null when it succeeded.</param>
    /// <param name="error">The error to report to the caller.</param>
    private static MatchSeat Change(MatchSeat seat, (ImmutableArray<MemoryEntry> Entries, string? Error) result, out string? error)
    {
        error = result.Error;
        return seat with { Memory = seat.Memory with { Entries = result.Entries } };
    }
}
