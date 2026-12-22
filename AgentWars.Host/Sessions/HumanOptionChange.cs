using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Checks and applies the options of several humans that a <c>changeOptions</c> request carries.</summary>
/// <remarks>
/// <para>Purpose: Keeps the turn timer, what a drop does, the pause option and the beat limit between humans apart from the older options, so that each file stays small. What a knocked-out player sees is fixed at the start and is not here.</para>
/// <para>When to use: By <see cref="OptionRequests"/>, which checks first and applies second.</para>
/// <para>Expected outcome: A value that is not offered is refused with a sentence, and a value that is missing changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HumanOptionChange
{
    /// <summary>The text of no turn timer in a request.</summary>
    /// <remarks>
    /// <para>Purpose: A request carries the timer as text, so that "off" and "leave it" differ.</para>
    /// <para>When to use: By <see cref="Check"/> and <see cref="Apply"/>.</para>
    /// <para>Expected outcome: "off".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TimerOff = "off";

    /// <summary>Checks the options of several humans in a request.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a value that is not one of the offered values, before anything changes.</para>
    /// <para>When to use: Before <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Null when every value that is given is offered, otherwise the sentence for the first one that is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    public static string? Check(ChangeOptionsRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.TurnTimer is { } timer && !TryReadTimer(timer, out _))
        {
            return "The turn timer must be off, 2, 3, 5, 10 or 15 minutes.";
        }

        if ((request.PlayerDrops is { } drops && !Enum.IsDefined(drops)) || (request.PauseOnDisconnect is { } pause && !Enum.IsDefined(pause)))
        {
            return "The options for players who drop are not known.";
        }

        return request.HumanBeatLimit is { } limit && !IsLimit(limit) ? "The beat limit between players must be 20, 30, 40, 50, 100 or unlimited." : null;
    }

    /// <summary>Applies the options of several humans to a state.</summary>
    /// <remarks>
    /// <para>Purpose: Sets each value that the request gives and leaves the rest, including what a knocked-out player sees.</para>
    /// <para>When to use: After <see cref="Check"/> passed, inside the change that the host seat asked for.</para>
    /// <para>Expected outcome: The state, unchanged when nothing differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="request">The checked request.</param>
    public static MatchState Apply(MatchState state, ChangeOptionsRequest request)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        HumanSettings now = state.Settings.Humans;
        HumanSettings humans = now with
        {
            TurnTimerMinutes = request.TurnTimer is { } timer && TryReadTimer(timer, out int? minutes) ? minutes : now.TurnTimerMinutes,
            PlayerDrops = request.PlayerDrops ?? now.PlayerDrops,
            PauseOnDisconnect = request.PauseOnDisconnect ?? now.PauseOnDisconnect,
        };
        BattleSettings battles = request.HumanBeatLimit is { } limit ? state.Settings.Battles with { HumanBeatLimit = HumanBeatLimits.FromStored(limit) } : state.Settings.Battles;
        return humans == now && battles == state.Settings.Battles
            ? state
            : state with { Settings = state.Settings with { Humans = humans, Battles = battles } };
    }

    /// <summary>Reads a timer that a request names.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts "off" and the offered minutes as plain digits, and nothing else. A leading plus, a space or a zero in front is not plain digits.</para>
    /// <para>When to use: By <see cref="Check"/> and <see cref="Apply"/>.</para>
    /// <para>Expected outcome: True with the minutes, or null for off, and false for a text that is not offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="minutes">The minutes, or null for off.</param>
    private static bool TryReadTimer(string text, out int? minutes)
    {
        minutes = null;
        if (string.Equals(text, TimerOff, StringComparison.Ordinal))
        {
            return true;
        }

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && HumanSettings.IsOffered(parsed)
            && string.Equals(text, parsed.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal))
        {
            minutes = parsed;
            return true;
        }

        return false;
    }

    /// <summary>Tells whether a text is an offered beat limit between humans.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts "unlimited" and the offered numbers as plain digits, and nothing else.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: True for an offered limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static bool IsLimit(string text)
    {
        try
        {
            return string.Equals(HumanBeatLimits.ToStored(HumanBeatLimits.FromStored(text)), text, StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
