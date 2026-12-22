using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Scenarios;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Host.Runner;

/// <summary>Everything a match needs to open: its seats, its settings and its seed.</summary>
/// <remarks>
/// <para>Purpose: One value that the new-game screen, the console program and the tests all hand to the host. The settings are checked before anything is created, so a bad value never reaches the rules.</para>
/// <para>When to use: By <c>HostedMatch.Create</c>, and by <see cref="LocalMatchRequest"/> through its optional settings.</para>
/// <para>Expected outcome: With <see cref="DefaultSettings"/> the opening state is the one the host always made, with the random numbers drawn in the same order.</para>
/// <para>Exceptions: <see cref="Checked"/> throws <see cref="ArgumentException"/> for a bad option. The message names the option and never its value.</para>
/// </remarks>
/// <param name="Seats">What each seat asks for.</param>
/// <param name="Settings">The match settings.</param>
/// <param name="Seed">The seed that the opening random numbers start from.</param>
public sealed record MatchOpening(ImmutableArray<SeatRequest> Seats, MatchSettings Settings, uint Seed)
{
    /// <summary>The settings that every hosted match had before they could be chosen.</summary>
    /// <remarks>
    /// <para>Purpose: A medium game, last side standing, fog of war on and the low bonuses, as the reference starts.</para>
    /// <para>When to use: When nothing else is asked for.</para>
    /// <para>Expected outcome: The same value each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchSettings DefaultSettings { get; } = new(GameSize.Medium, new VictorySettings(VictoryRule.LastSideStanding, null), true)
    {
        Bonuses = MatchBonuses.Default,
    };

    /// <summary>Checks the settings.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a size, a rule, a turn limit, a bonus level or a starting month that the rules do not offer, before any state or random number exists.</para>
    /// <para>When to use: By <c>HostedMatch.Create</c>, before the opening.</para>
    /// <para>Expected outcome: This value, when every option is valid.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> whose message names the option and not the value that was given.</para>
    /// </remarks>
    /// <returns>This opening.</returns>
    public MatchOpening Checked()
    {
        MatchSettings settings = Settings ?? throw new ArgumentException("The match settings are missing.", nameof(Settings));
        Require(Enum.IsDefined(settings.Size), "game size");
        Require(settings.Victory is not null && Enum.IsDefined(settings.Victory.Rule), "victory rule");
        Require(settings.Victory == VictorySettings.ForRequest(settings.Victory!.Rule, settings.Victory.TurnLimit), "turn limit");
        MatchBonuses bonuses = settings.Bonuses ?? throw new ArgumentException("The bonuses option is missing.", nameof(Settings));
        Require(Enum.IsDefined(bonuses.Origin), "origin bonus");
        Require(Enum.IsDefined(bonuses.Terrain), "terrain bonus");
        Require(Enum.IsDefined(bonuses.Weather), "weather bonus");
        Require(Enum.IsDefined(bonuses.Tech), "tech bonus");
        Require(bonuses.StartMonth is >= 1 and <= 12, "starting month");
        BattleSettings battles = settings.Battles ?? throw new ArgumentException("The battles option is missing.", nameof(Settings));
        Require(Enum.IsDefined(battles.AiOnly), "AI-only battles");
        Require(battles.BeatLimit is null || VictorySettings.IsOffered(battles.BeatLimit.Value), "AI-only beat limit");
        Require(Enum.IsDefined(battles.WithHumans), "human battles");
        Require(battles.HumanBeatLimit is null || HumanBeatLimits.IsOffered(battles.HumanBeatLimit.Value), "beat limit between humans");
        HumanSettings humans = settings.Humans ?? throw new ArgumentException("The options for several humans are missing.", nameof(Settings));
        Require(humans.TurnTimerMinutes is null || HumanSettings.IsOffered(humans.TurnTimerMinutes.Value), "turn timer");
        Require(Enum.IsDefined(humans.PlayerDrops), "player drops");
        Require(Enum.IsDefined(humans.PauseOnDisconnect), "pause on disconnect");
        Require(Enum.IsDefined(humans.KnockedOutSee), "knocked-out view");
        return this;
    }

    /// <summary>Throws for an option that is not valid.</summary>
    /// <remarks>
    /// <para>Purpose: One place that words the refusal, with the option's name only.</para>
    /// <para>When to use: By <see cref="Checked"/>.</para>
    /// <para>Expected outcome: Nothing when the condition holds.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/>.</para>
    /// </remarks>
    /// <param name="valid">Whether the option is valid.</param>
    /// <param name="option">The option's name.</param>
    private static void Require(bool valid, string option)
    {
        if (!valid)
        {
            throw new ArgumentException($"The {option} option is not one that is offered.");
        }
    }
}
