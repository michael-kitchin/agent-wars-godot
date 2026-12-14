using System.Collections.Immutable;

namespace AgentWars.Core.Replies;

/// <summary>What a reply asks for the list of sides whose automatic fire is held.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>HoldAutomaticFireAgainstChoice</c>: the list is replaced, or cleared. A missing field and an empty list ask for nothing, and are not a choice.</para>
/// <para>When to use: Read from <see cref="ParsedReply.HoldChoice"/>.</para>
/// <para>Expected outcome: One of the nested records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record HoldChoice
{
    /// <summary>Replaces the list with these side codes.</summary>
    /// <param name="SideCodes">The codes in lower case, without duplicates, in the order written.</param>
    public sealed record Replace(ImmutableArray<string> SideCodes) : HoldChoice;

    /// <summary>Clears the list.</summary>
    public sealed record Clear : HoldChoice;
}
