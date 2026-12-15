namespace AgentWars.Presentation.Lobby;

/// <summary>A place of the new-game panel inside the map's area.</summary>
/// <remarks>
/// <para>Purpose: The left and top edge of the panel, in pixels from the area's top-left corner.</para>
/// <para>When to use: As the result of <see cref="LobbyPanelPlace.Clamp"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
public readonly record struct PanelOffset(float Left, float Top);
