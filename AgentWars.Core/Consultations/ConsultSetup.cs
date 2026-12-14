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
    public required IModelCalls Calls { get; init; }

    public required TimeProvider Time { get; init; }

    public required Random Jitter { get; init; }

    public required ConsultWorkspace Workspace { get; init; }

    public required SeatModel Model { get; init; }

    public required ModelFacts Facts { get; init; }

    public required EnvelopeGates Gates { get; init; }

    public required JsonObject ResponseFormat { get; init; }

    public required ConsultTelemetry Telemetry { get; init; }

    public required ConsultUsage Usage { get; init; }

    public SeatId Seat => Workspace.Seat;

    public int Turn => Workspace.View.State.TurnNumber;
}
