namespace AgentWars.Presentation.Lobby;

/// <summary>Describes one saved match for a row of the Load panel.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="SavedMatchRows"/>. The client copies what the file's header says into it.</para>
/// <para>When to use: For each file the Load panel lists.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapName">The name of the map the match is played on.</param>
/// <param name="Turn">The turn the match has reached.</param>
/// <param name="IsFinished">Whether the match has ended.</param>
/// <param name="HumanSeats">How many active seats are held by a person.</param>
/// <param name="AiSeats">How many active seats are led by the AI.</param>
/// <param name="SavedAt">When the file was last written.</param>
public sealed record SavedMatchFileInput(string MapName, int Turn, bool IsFinished, int HumanSeats, int AiSeats, DateTimeOffset SavedAt);
