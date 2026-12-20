using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Lobby;

/// <summary>Steps one option of the host's lobby to its next choice.</summary>
/// <remarks>
/// <para>Purpose: Each editable option row of the lobby is a button that goes to the next choice and wraps around, so the screen needs no menu for each row and the order of the choices is one rule.</para>
/// <para>When to use: When the host player presses the value of an option row.</para>
/// <para>Expected outcome: The settings with that one option changed. An unknown key changes nothing. The beat limit between players is kept when battles are not offered between players.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HostOptionCycle
{
    /// <summary>Gives the settings after one press.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the choice list of <see cref="HumanOptionTexts"/> for the row's key.</para>
    /// <para>When to use: When a row is pressed.</para>
    /// <para>Expected outcome: The next choice, or the first one after the last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The row's key, as <see cref="HostLobbyModel"/> names it.</param>
    /// <param name="current">The settings now.</param>
    public static LobbySettingsInput Next(string key, LobbySettingsInput current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return key switch
        {
            "TurnTimer" => current with { TurnTimerMinutes = After(HumanOptionTexts.TurnTimers, current.TurnTimerMinutes) },
            "Battles" => current with { Battles = After(HumanOptionTexts.BattleChoices, current.Battles) },
            "HumanBeatLimit" => current with { HumanBeatLimit = After(HumanOptionTexts.HumanBeatLimits, current.HumanBeatLimit) },
            "PlayerDrops" => current with { PlayerDrops = After(HumanOptionTexts.DropChoices, current.PlayerDrops) },
            "Pause" => current with { PauseOnDisconnect = After(HumanOptionTexts.PauseChoices, current.PauseOnDisconnect) },
            "KnockedOutSee" => current with { KnockedOutSee = After(HumanOptionTexts.KnockedOutChoices, current.KnockedOutSee) },
            "KnockedOutMessage" => current with { KnockedOutMayMessage = !current.KnockedOutMayMessage },
            "RevealDirect" => current with { RevealDirectMessages = !current.RevealDirectMessages },
            _ => current,
        };
    }

    /// <summary>Finds the choice after the current one.</summary>
    /// <remarks>
    /// <para>Purpose: A value that is not in the list starts at the first choice.</para>
    /// <para>When to use: By <see cref="Next"/>.</para>
    /// <para>Expected outcome: The next choice, wrapping to the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The type of the choices.</typeparam>
    /// <param name="choices">The choices in order.</param>
    /// <param name="current">The choice now.</param>
    private static T After<T>(ImmutableArray<T> choices, T current)
    {
        int index = choices.IndexOf(current);
        return choices[(index + 1) % choices.Length];
    }
}
