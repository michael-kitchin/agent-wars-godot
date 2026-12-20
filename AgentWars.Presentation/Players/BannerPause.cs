using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The pause, as a banner needs it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="MatchBanners"/> and <see cref="DropDialogModel"/>'s caller.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Paused">Whether the match is paused.</param>
/// <param name="Cause">Why.</param>
/// <param name="WaitedNames">The names of the players waited for.</param>
/// <param name="QuestionOpen">Whether the host is still deciding.</param>
/// <param name="CanAnswer">Whether this client may answer.</param>
/// <param name="ResumedAfterEmpty">Whether the match was paused while nobody was connected and this client is the first back.</param>
/// <param name="InBattle">Whether a battle is on, so the waiting banner says that the battle is paused.</param>
public sealed record BannerPause(bool Paused, PauseCauseInput Cause, ImmutableArray<string> WaitedNames, bool QuestionOpen, bool CanAnswer, bool ResumedAfterEmpty,
    bool InBattle = false);
