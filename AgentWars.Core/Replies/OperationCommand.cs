using AgentWars.Core.Operations;

namespace AgentWars.Core.Replies;

/// <summary>One entry of the <c>operations</c> list after it is read.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationCommand</c> of <c>operationCommandParsing.ts</c>: a launch from an offered option, a launch from an objective and a method, or a cancel.</para>
/// <para>When to use: Read from <see cref="ParsedReply.Operations"/>.</para>
/// <para>Expected outcome: One of the nested records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record OperationCommand
{
    /// <summary>Launches the operation of an offered option.</summary>
    /// <param name="Option">The option letter in upper case.</param>
    public sealed record LaunchOption(string Option) : OperationCommand;

    /// <summary>Launches an operation on an objective by a method.</summary>
    /// <param name="Objective">The hex code in upper case.</param>
    /// <param name="Method">The method.</param>
    public sealed record LaunchObjective(string Objective, OperationChoiceMethod Method) : OperationCommand;

    /// <summary>Cancels a stored operation.</summary>
    /// <param name="Id">The operation ID as written.</param>
    public sealed record Cancel(string Id) : OperationCommand;
}
