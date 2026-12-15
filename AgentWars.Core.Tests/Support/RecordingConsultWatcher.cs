using System.Collections.Concurrent;
using AgentWars.Core.Consultations;

namespace AgentWars.Core.Tests.Support;

/// <summary>A watcher that keeps what it hears.</summary>
/// <remarks>
/// <para>Purpose: Lets a test read the lines, the costs and the tool uses of a consultation.</para>
/// <para>When to use: Pass it to a consultation or a model commander in a test.</para>
/// <para>Expected outcome: Every call is kept in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RecordingConsultWatcher : IConsultWatcher
{
    /// <summary>The lines heard, with whether each is an error.</summary>
    public ConcurrentQueue<(string Line, bool IsError)> Lines { get; } = new();

    /// <summary>The costs heard.</summary>
    public ConcurrentQueue<double?> Costs { get; } = new();

    /// <summary>The tool uses heard, by group.</summary>
    public ConcurrentQueue<string> Tools { get; } = new();

    /// <summary>Keeps a line.</summary>
    /// <remarks>
    /// <para>Purpose: Records it.</para>
    /// <para>When to use: Called by the consultation.</para>
    /// <para>Expected outcome: The line is in <see cref="Lines"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="isError">Whether it is an error.</param>
    public void LineWritten(string line, bool isError) => Lines.Enqueue((line, isError));

    /// <summary>Keeps a cost.</summary>
    /// <remarks>
    /// <para>Purpose: Records it.</para>
    /// <para>When to use: Called by the consultation.</para>
    /// <para>Expected outcome: The cost is in <see cref="Costs"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cost">The cost.</param>
    public void CallFinished(double? cost) => Costs.Enqueue(cost);

    /// <summary>Keeps a tool use.</summary>
    /// <remarks>
    /// <para>Purpose: Records it.</para>
    /// <para>When to use: Called by the consultation.</para>
    /// <para>Expected outcome: The group is in <see cref="Tools"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groupId">The group.</param>
    public void ToolUsed(string groupId) => Tools.Enqueue(groupId);
}
