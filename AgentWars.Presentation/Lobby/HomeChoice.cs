using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lobby;

/// <summary>One home as a single row's dropdown shows it.</summary>
/// <remarks>
/// <para>Purpose: A home that another row holds stays in the list, disabled and with that row's name, so the player can see who has it, as the reference's new-game panel does.</para>
/// <para>When to use: Built by <see cref="LobbyModel.HomeChoices"/> for a row's dropdown.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Home">The home.</param>
/// <param name="TakenBy">The name of the row that holds it, such as "You" or "Opponent 1", or null when the row may choose it.</param>
public sealed record HomeChoice(HomeSummary Home, string? TakenBy)
{
    /// <summary>Whether another row holds the home.</summary>
    public bool IsTaken => TakenBy is not null;

    /// <summary>The dropdown's text: the home's name, and the holder's name after a dot when it is taken.</summary>
    public string Text => TakenBy is null ? Home.DisplayName : $"{Home.DisplayName} · {TakenBy}";
}
