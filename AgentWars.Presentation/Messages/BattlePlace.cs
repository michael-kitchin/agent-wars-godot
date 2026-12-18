namespace AgentWars.Presentation.Messages;

/// <summary>The battle and beat that a client knows to be open.</summary>
/// <remarks>
/// <para>Purpose: A message that commanders write in a battle is filed under the beat, and the host does not say which one it is.</para>
/// <para>When to use: Made from each battle view that arrives, and read by <see cref="SpokenMessage.PlacedIn"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's ID.</param>
/// <param name="Beat">The beat that is planned.</param>
/// <param name="Turn">The turn that the battle is fought in.</param>
public sealed record BattlePlace(string Battle, int Beat, int Turn);
