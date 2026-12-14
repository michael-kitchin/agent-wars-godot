using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>What one consultation shares among its steps.</summary>
/// <remarks>
/// <para>Purpose: Groups the services and the figures of a consultation in one parameter.</para>
/// <para>When to use: Made once by <see cref="Consultation"/>.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ConsultSetup
{
    /// <summary>The model service.</summary>
    /// <remarks>
    /// <para>Purpose: Sends each request.</para>
    /// <para>When to use: For every round.</para>
    /// <para>Expected outcome: The real client, or a scripted one in a test.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IModelCalls Calls { get; init; }

    /// <summary>The clock.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the time budget and the waits between retries.</para>
    /// <para>When to use: When a round starts or a retry waits.</para>
    /// <para>Expected outcome: The system clock unless a test gives another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimeProvider Time { get; init; }

    /// <summary>The random numbers of the retry waits.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads the retries of several seats. It never decides anything in the game.</para>
    /// <para>When to use: When a retry waits.</para>
    /// <para>Expected outcome: Separate from the match's random sources.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Random Jitter { get; init; }

    /// <summary>The consultation's copy of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The tools read and change it.</para>
    /// <para>When to use: For each tool call.</para>
    /// <para>Expected outcome: Never the live state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultWorkspace Workspace { get; init; }

    /// <summary>The seat's key, model and choices.</summary>
    /// <remarks>
    /// <para>Purpose: Goes with each request.</para>
    /// <para>When to use: For every round.</para>
    /// <para>Expected outcome: Prints without the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatModel Model { get; init; }

    /// <summary>What is known about the model.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether tools and a tool choice are sent.</para>
    /// <para>When to use: When a request is built.</para>
    /// <para>Expected outcome: Read once at the start of the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ModelFacts Facts { get; init; }

    /// <summary>Which parts the answer may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Shapes the repair request.</para>
    /// <para>When to use: When a reply has to be repaired.</para>
    /// <para>Expected outcome: The gates that the prompt and the schema used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required EnvelopeGates Gates { get; init; }

    /// <summary>The schema of the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Goes with each request, and the client leaves it out for a model that refuses it.</para>
    /// <para>When to use: For every round.</para>
    /// <para>Expected outcome: The same object for the whole consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required JsonObject ResponseFormat { get; init; }

    /// <summary>The collector of rounds, calls and fallbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Ends up in the result.</para>
    /// <para>When to use: Whenever something is recorded.</para>
    /// <para>Expected outcome: One for each consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultTelemetry Telemetry { get; init; }

    /// <summary>The collector of tokens and cost.</summary>
    /// <remarks>
    /// <para>Purpose: Ends up in the result.</para>
    /// <para>When to use: After each reply.</para>
    /// <para>Expected outcome: One for each consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultUsage Usage { get; init; }

    /// <summary>The seat that is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat in log lines.</para>
    /// <para>When to use: By the rounds.</para>
    /// <para>Expected outcome: The workspace's seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId Seat => Workspace.Seat;

    /// <summary>The turn of the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Names the turn in log lines.</para>
    /// <para>When to use: By the rounds.</para>
    /// <para>Expected outcome: The turn number when the consultation started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turn => Workspace.View.State.TurnNumber;
}
