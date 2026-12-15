namespace AgentWars.Presentation.Names;

/// <summary>The names of one frame and what to remember of them.</summary>
/// <remarks>
/// <para>Purpose: What <see cref="PlaceNameFrame.Work"/> gives back.</para>
/// <para>When to use: The layer draws <see cref="Names"/> and hands <see cref="Memory"/> to the next frame.</para>
/// <para>Expected outcome: Land, water and city names together.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Names">The names to draw.</param>
/// <param name="Memory">What the next frame needs.</param>
public sealed record PlaceNameFrameResult(IReadOnlyList<DrawnPlaceName> Names, PlaceNameMemory Memory);
