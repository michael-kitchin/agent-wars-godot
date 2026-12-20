using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>What a replay of exported consultations needs to know about its export.</summary>
/// <remarks>
/// <para>Purpose: The consultations of the earlier exports and of the talk exports share one replay, but read their text from different places, play with messages on or off, and compare different tables.</para>
/// <para>When to use: By the replay tests.</para>
/// <para>Expected outcome: The reader of the exported text, the messages setting and the tables to compare.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">Reads the text of an exported message from its places.</param>
/// <param name="Messages">Whether the talk stage is on.</param>
/// <param name="Tables">The tables that the stored state is compared on.</param>
/// <param name="Build">Builds the state before a step when the export holds more than the plain tables, such as a battle that is open. Null reads the tables only.</param>
internal sealed record ReplayKind(Func<JsonElement, string> Text, bool Messages, ImmutableArray<string> Tables, Func<ReplayMatch, ExportedAiStep, MatchState>? Build = null);
