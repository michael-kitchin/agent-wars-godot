using AgentWars.Presentation.Diagnostics;
using Godot;

namespace AgentWars.Godot;

/// <summary>The engine's logger that counts errors nobody handled.</summary>
/// <remarks>
/// <para>Purpose: Counts the engine's own errors and the script errors, which include an exception that a callback threw and the engine caught. The count feeds the one-time notice.</para>
/// <para>When to use: <see cref="ClientDiagnostics"/> adds it to the engine and removes it again.</para>
/// <para>Expected outcome: Each error of type Error or Script that does not come from the client's own sink adds one to the count. Warnings and shader messages are ignored.</para>
/// <para>Exceptions: None. The engine calls it from any thread, at the same time, and forbids logging from it, so it calls no engine function and no logger.</para>
/// </remarks>
internal sealed partial class ErrorWatch : Logger
{
    /// <summary>The count to add to.</summary>
    public required UnexpectedErrors Errors { get; init; }

    /// <summary>Counts one error.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the engine's logger hook.</para>
    /// <para>When to use: Only the engine calls it.</para>
    /// <para>Expected outcome: The count grows for an error or script error that is not the sink's own write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="function">The function that raised it.</param>
    /// <param name="file">The file that raised it.</param>
    /// <param name="line">The line that raised it.</param>
    /// <param name="code">The code that failed.</param>
    /// <param name="rationale">The reason.</param>
    /// <param name="editorNotify">Whether the editor is told.</param>
    /// <param name="errorType">The kind, from <see cref="Logger.ErrorType"/>.</param>
    /// <param name="scriptBacktraces">The script stacks.</param>
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, global::Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (OwnLogWrites.IsActive)
        {
            return;
        }

        if (errorType == (int)ErrorType.Error || errorType == (int)ErrorType.Script)
        {
            Errors.Report();
        }
    }
}
