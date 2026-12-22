using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Stores the options of a match that matter when several people play it.</summary>
/// <remarks>
/// <para>Purpose: Writes the turn timer, what happens when a player drops, when the match pauses and what a knocked-out player sees, apart from the options of battles and messages.</para>
/// <para>When to use: By the match file, with the other config groups.</para>
/// <para>Expected outcome: Four keys on a write. A key that is missing reads as its default, so a file written before the options reads as a match with none of them. A value that is not an option refuses the file.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a stored value that is not an option.</para>
/// </remarks>
internal sealed class HumanOptionsConfig : IConfigGroup
{
    /// <summary>The key of the turn timer.</summary>
    /// <remarks>
    /// <para>Purpose: Names the stored minutes, or "off".</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frozen key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TimerKey = "turn_timer_minutes";

    /// <summary>The key of what a drop does.</summary>
    /// <remarks>
    /// <para>Purpose: Names the stored choice.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frozen key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string DropsKey = "player_drops";

    /// <summary>The key of the pause option.</summary>
    /// <remarks>
    /// <para>Purpose: Names the stored choice.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frozen key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string PauseKey = "pause_on_disconnect";

    /// <summary>The key of what a knocked-out player sees.</summary>
    /// <remarks>
    /// <para>Purpose: Names the stored choice.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frozen key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SeeKey = "knocked_out_see";

    /// <summary>The text of no timer.</summary>
    /// <remarks>
    /// <para>Purpose: A key that holds a number would otherwise need a second key for "no timer".</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: "off".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TimerOff = "off";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        HumanSettings settings = state.Settings.Humans;
        yield return new(TimerKey, settings.TurnTimerMinutes is { } minutes ? ConfigValues.Text(minutes) : TimerOff);
        yield return new(DropsKey, settings.PlayerDrops == PlayerDrops.AskHost ? "ask_host" : "standing_orders");
        yield return new(PauseKey, settings.PauseOnDisconnect == PauseOnDisconnect.AllHumanOnly ? "all_human_only" : "any_match");
        yield return new(SeeKey, settings.KnockedOutSee == KnockedOutSee.EverySide ? "every_side" : "own_view");
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        var settings = new HumanSettings(
            Timer(values.GetValueOrDefault(TimerKey)),
            Choice(values, DropsKey, "standing_orders", PlayerDrops.StandingOrders, "ask_host", PlayerDrops.AskHost),
            Choice(values, PauseKey, "any_match", PauseOnDisconnect.AnyMatch, "all_human_only", PauseOnDisconnect.AllHumanOnly),
            Choice(values, SeeKey, "own_view", KnockedOutSee.OwnView, "every_side", KnockedOutSee.EverySide));
        return state with { Settings = state.Settings with { Humans = settings } };
    }

    /// <summary>Reads the stored timer.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key and "off" are no timer, and any other text must be an offered number of minutes.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The minutes, or null.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for another text.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null.</param>
    private static int? Timer(string? text)
    {
        if (text is null || string.Equals(text, TimerOff, StringComparison.Ordinal))
        {
            return null;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) && HumanSettings.IsOffered(minutes)
            ? minutes
            : throw new MatchStorageException($"The match file has '{text}' for '{TimerKey}', which is not an offered turn timer.");
    }

    /// <summary>Reads a choice between two stored words.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a missing key as the first choice, which is the default of every option here, and refuses any other word.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The choice that the word names.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for another word.</para>
    /// </remarks>
    /// <typeparam name="T">The option's type.</typeparam>
    /// <param name="values">The stored values.</param>
    /// <param name="key">The key to read.</param>
    /// <param name="defaultWord">The word of the default.</param>
    /// <param name="defaultChoice">The default.</param>
    /// <param name="otherWord">The word of the other choice.</param>
    /// <param name="otherChoice">The other choice.</param>
    private static T Choice<T>(IReadOnlyDictionary<string, string> values, string key, string defaultWord, T defaultChoice, string otherWord, T otherChoice)
    {
        string? text = values.GetValueOrDefault(key);
        if (text is null || string.Equals(text, defaultWord, StringComparison.Ordinal))
        {
            return defaultChoice;
        }

        return string.Equals(text, otherWord, StringComparison.Ordinal)
            ? otherChoice
            : throw new MatchStorageException($"The match file has '{text}' for '{key}', which is not an option.");
    }
}
