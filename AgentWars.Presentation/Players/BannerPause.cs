using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The pause, as a banner needs it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="MatchBanners"/> and <see cref="DropDialogModel"/>'s caller.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BannerPause
{
    /// <summary>Whether the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the match is paused.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Paused { get; init; }

    /// <summary>Why.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies why.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PauseCauseInput Cause { get; init; }

    /// <summary>The names of the players waited for.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the names of the players waited for.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> WaitedNames { get; init; }

    /// <summary>Whether the host is still deciding.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host is still deciding.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool QuestionOpen { get; init; }

    /// <summary>Whether this client may answer.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client may answer.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanAnswer { get; init; }

    /// <summary>Whether the match was paused while nobody was connected and this client is the first back.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the match was paused while nobody was connected and this client is the first back.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ResumedAfterEmpty { get; init; }

    /// <summary>Whether a battle is on, so the waiting banner says that the battle is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a battle is on, so the waiting banner says that the battle is paused.</para>
    /// <para>When to use: Set it when a <see cref="BannerPause"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }
}
