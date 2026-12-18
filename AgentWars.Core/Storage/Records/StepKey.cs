using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Records;

/// <summary>Names a step of a match: a strategic turn, or one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Gives every record in the match file the key of the step it belongs to, as the reference does: <c>s{turn}</c>, or <c>s{turn}-b{battle}-t{beat}</c> inside a battle.</para>
/// <para>When to use: When a record is made, and when the file's steps are read back.</para>
/// <para>Expected outcome: <see cref="ToString"/> and <see cref="TryParse"/> are inverses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The strategic turn.</param>
/// <param name="Battle">The open battle, or null in a strategic step.</param>
/// <param name="Beat">The beat number inside the battle, or 0 in a strategic step.</param>
public readonly record struct StepKey(int Turn, BattleId? Battle, int Beat)
{
    /// <summary>Makes the key of the step that a state shows.</summary>
    /// <remarks>
    /// <para>Purpose: A frame carries the key of the state it shows.</para>
    /// <para>When to use: When a frame is written.</para>
    /// <para>Expected outcome: The battle's key while a battle is open, otherwise the turn's.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public static StepKey Of(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Battle is { } battle ? new StepKey(state.TurnNumber, battle.Id, battle.Beat) : new StepKey(state.TurnNumber, null, 0);
    }

    /// <summary>Reads a key from its text.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the keys that the file holds.</para>
    /// <para>When to use: When the steps of a file are listed.</para>
    /// <para>Expected outcome: The key, or null when the text is not one. A battle's id holds dashes, so the beat is found from the end of the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static StepKey? TryParse(string? text)
    {
        if (text is not { Length: > 1 } || text[0] != 's')
        {
            return null;
        }

        int dash = text.IndexOf("-b", StringComparison.Ordinal);
        if (dash < 0)
        {
            return Number(text.AsSpan(1)) is { } only ? new StepKey(only, null, 0) : null;
        }

        int beatAt = text.LastIndexOf("-t", StringComparison.Ordinal);
        if (beatAt < dash + 2 || Number(text.AsSpan(1, dash - 1)) is not { } turn || Number(text.AsSpan(beatAt + 2)) is not { } beat)
        {
            return null;
        }

        return new StepKey(turn, new BattleId(text[(dash + 2)..beatAt]), beat);
    }

    /// <summary>Writes the key as the file holds it.</summary>
    /// <remarks>
    /// <para>Purpose: The text of the <c>step_key</c> column.</para>
    /// <para>When to use: When a record is written.</para>
    /// <para>Expected outcome: <c>s4</c>, or <c>s4-btb-8a…-4-1-t3</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override string ToString() =>
        Battle is { } battle ? string.Create(CultureInfo.InvariantCulture, $"s{Turn}-b{battle.Value}-t{Beat}") : string.Create(CultureInfo.InvariantCulture, $"s{Turn}");

    /// <summary>Reads a number in a key.</summary>
    /// <remarks>
    /// <para>Purpose: A key has only digits, with no sign and no space.</para>
    /// <para>When to use: By <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? Number(ReadOnlySpan<char> text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : null;
}
