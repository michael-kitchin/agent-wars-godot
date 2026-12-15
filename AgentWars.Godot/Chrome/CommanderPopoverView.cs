using AgentWars.Presentation.Commanders;

namespace AgentWars.Godot.Chrome;

/// <summary>What the commander popover shows when it opens.</summary>
/// <remarks>
/// <para>Purpose: Gathers a row's title, short home name, settings, copy button and key note in one value, so that opening the popover takes few arguments.</para>
/// <para>When to use: By the new-game screen, each time it opens or replaces the popover.</para>
/// <para>Expected outcome: An immutable value. It holds no key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title, such as "Opponent 1 commander".</param>
/// <param name="DefaultNickname">The short home name that an empty nickname means.</param>
/// <param name="Choice">The row's settings.</param>
/// <param name="Copy">The copy button, or null.</param>
/// <param name="KeyNote">The line under the key field.</param>
internal sealed record CommanderPopoverView(string Title, string DefaultNickname, CommanderChoice Choice, CopyButton? Copy, string KeyNote);
