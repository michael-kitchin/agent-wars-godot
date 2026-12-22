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

    /// <summary>Lists the choices of a row as the words its drop-down shows.</summary>
    /// <remarks>
    /// <para>Purpose: The host's option rows are drop-downs, as on the solo screen, and the words come from the same texts as the read-only rows.</para>
    /// <para>When to use: When a row is built.</para>
    /// <para>Expected outcome: One label for each choice in the order that <see cref="Next"/> walks, or none for an unknown key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The row's key.</param>
    public static ImmutableArray<string> Labels(string key) => key switch
    {
        "TurnTimer" => [.. HumanOptionTexts.TurnTimers.Select(HumanOptionTexts.TurnTimerValue)],
        "Battles" => [.. HumanOptionTexts.BattleChoices.Select(HumanOptionTexts.BattlesValue)],
        "HumanBeatLimit" => [.. HumanOptionTexts.HumanBeatLimits.Select(HumanOptionTexts.HumanBeatLimitValue)],
        "PlayerDrops" => [.. HumanOptionTexts.DropChoices.Select(HumanOptionTexts.DropsValue)],
        "Pause" => [.. HumanOptionTexts.PauseChoices.Select(HumanOptionTexts.PauseValue)],
        "KnockedOutSee" => [.. HumanOptionTexts.KnockedOutChoices.Select(HumanOptionTexts.KnockedOutValue)],
        _ => [],
    };

    /// <summary>Tells which choice of a row is the current one.</summary>
    /// <remarks>
    /// <para>Purpose: A drop-down opens on the value that the lobby holds.</para>
    /// <para>When to use: When a row is built.</para>
    /// <para>Expected outcome: An index into <see cref="Labels"/>, or 0 for an unknown key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The row's key.</param>
    /// <param name="current">The settings now.</param>
    public static int Selected(string key, LobbySettingsInput current)
    {
        ArgumentNullException.ThrowIfNull(current);
        int index = key switch
        {
            "TurnTimer" => HumanOptionTexts.TurnTimers.IndexOf(current.TurnTimerMinutes),
            "Battles" => HumanOptionTexts.BattleChoices.IndexOf(current.Battles),
            "HumanBeatLimit" => HumanOptionTexts.HumanBeatLimits.IndexOf(current.HumanBeatLimit),
            "PlayerDrops" => HumanOptionTexts.DropChoices.IndexOf(current.PlayerDrops),
            "Pause" => HumanOptionTexts.PauseChoices.IndexOf(current.PauseOnDisconnect),
            "KnockedOutSee" => HumanOptionTexts.KnockedOutChoices.IndexOf(current.KnockedOutSee),
            _ => 0,
        };
        return Math.Max(index, 0);
    }

    /// <summary>Gives the settings after a choice is picked in a drop-down.</summary>
    /// <remarks>
    /// <para>Purpose: A drop-down names the choice by its index, and the rule that maps it to a setting stays here.</para>
    /// <para>When to use: When the host player picks a choice.</para>
    /// <para>Expected outcome: The settings with that one option changed. An unknown key or an index out of range changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The row's key.</param>
    /// <param name="current">The settings now.</param>
    /// <param name="index">The picked index.</param>
    public static LobbySettingsInput Pick(string key, LobbySettingsInput current, int index)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (index < 0 || index >= Labels(key).Length)
        {
            return current;
        }

        return key switch
        {
            "TurnTimer" => current with { TurnTimerMinutes = HumanOptionTexts.TurnTimers[index] },
            "Battles" => current with { Battles = HumanOptionTexts.BattleChoices[index] },
            "HumanBeatLimit" => current with { HumanBeatLimit = HumanOptionTexts.HumanBeatLimits[index] },
            "PlayerDrops" => current with { PlayerDrops = HumanOptionTexts.DropChoices[index] },
            "Pause" => current with { PauseOnDisconnect = HumanOptionTexts.PauseChoices[index] },
            "KnockedOutSee" => current with { KnockedOutSee = HumanOptionTexts.KnockedOutChoices[index] },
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
