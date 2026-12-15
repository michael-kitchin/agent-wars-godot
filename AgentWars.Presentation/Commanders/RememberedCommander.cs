namespace AgentWars.Presentation.Commanders;

/// <summary>One commander of the last started game, without its key.</summary>
/// <remarks>
/// <para>Purpose: Lets the next game copy the last game's commanders. The key is not remembered here, only whether the commander used the remembered key, so that a copy can ask the key store for it.</para>
/// <para>When to use: In <see cref="LastGameCommanders.Rows"/>.</para>
/// <para>Expected outcome: An immutable value with no key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Choice">The commander's choices.</param>
/// <param name="UsedRememberedKey">Whether the commander was started with the remembered key.</param>
public sealed record RememberedCommander(CommanderChoice Choice, bool UsedRememberedKey);
