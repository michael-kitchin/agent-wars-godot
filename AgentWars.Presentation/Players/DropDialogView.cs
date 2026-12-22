using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The drop dialog, worded.</summary>
/// <remarks>
/// <para>Purpose: The title, body and choices of the dialog.</para>
/// <para>When to use: Built by <see cref="DropDialogModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title.</param>
/// <param name="Body">The paragraph.</param>
/// <param name="Options">The three choices.</param>
/// <param name="OthersSee">What the other players read meanwhile, or null.</param>
/// <param name="Reason">Why this player is asked, or null.</param>
public sealed record DropDialogView(string Title, string Body, ImmutableArray<DropOption> Options, string? OthersSee, string? Reason);
