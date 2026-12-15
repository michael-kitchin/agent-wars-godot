using System.Collections.Immutable;

namespace AgentWars.Presentation.Settings;

/// <summary>One option on the Match tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Carries the label, the value as the new-game screen words it, the tip of the same control there, and for an option that can change its field, its choices and whether it is open.</para>
/// <para>When to use: Made by <see cref="MatchTabModel"/>.</para>
/// <para>Expected outcome: An immutable value with value equality, so the page can tell that a view changed nothing it shows. A row that the version does not offer carries the reference's not available tip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The row's name, for the control's node.</param>
/// <param name="Label">The label at the left.</param>
/// <param name="Value">What a locked control shows.</param>
/// <param name="Tip">The control's tip.</param>
/// <param name="IsCheck">Whether the control is a check box, whose value is On or Off.</param>
public sealed record MatchTabRow(string Name, string Label, string Value, string Tip, bool IsCheck = false)
{
    /// <summary>What a check row's value reads when the option is on.</summary>
    public const string OnValue = "On";

    /// <summary>What a check row's value reads when the option is off.</summary>
    public const string OffValue = "Off";

    /// <summary>Whether a check row's option is on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the page set a check box without comparing a word.</para>
    /// <para>When to use: When a check box is built.</para>
    /// <para>Expected outcome: True only for a check row whose value is <see cref="OnValue"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOn => IsCheck && string.Equals(Value, OnValue, StringComparison.Ordinal);

    /// <summary>The option the row sets, or null for a row that never changes.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the dialog which option a pick belongs to.</para>
    /// <para>When to use: When a control is picked.</para>
    /// <para>Expected outcome: Null for the size, the starting month, the fog and the options this version lacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchField? Field { get; init; }

    /// <summary>Whether the player can pick on this row now.</summary>
    /// <remarks>
    /// <para>Purpose: A row is open for the host seat while it plans a turn, and an agreement list also needs AI-to-AI messages.</para>
    /// <para>When to use: When the control is built.</para>
    /// <para>Expected outcome: False for every row of a player who is not the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen { get; init; }

    /// <summary>Whether the value in force changed while the player edited the row.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player that the value they edit over is no longer the one they started from.</para>
    /// <para>When to use: When the control is built.</para>
    /// <para>Expected outcome: True until the player picks the row again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Marked { get; init; }

    /// <summary>The entries of a list.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the controls of an open row their entries.</para>
    /// <para>When to use: When the control is built.</para>
    /// <para>Expected outcome: Empty for a check and for a locked row, which shows its value alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchChoice> Choices { get; init; } = [];

    /// <summary>The value of the selected entry, or of the check: 1 for on and 0 for off.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the control what to select.</para>
    /// <para>When to use: When the control is built.</para>
    /// <para>Expected outcome: A value of one of the choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Selected { get; init; }

    /// <summary>Compares two rows by value.</summary>
    /// <remarks>
    /// <para>Purpose: A record with a list compares the list by reference, so the rows say when they hold the same entries.</para>
    /// <para>When to use: By the page, to avoid rebuilding controls when a view changed nothing.</para>
    /// <para>Expected outcome: True when every part is equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other row.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(MatchTabRow? other) =>
        other is not null && Name == other.Name && Label == other.Label && Value == other.Value && Tip == other.Tip && IsCheck == other.IsCheck
        && Field == other.Field && IsOpen == other.IsOpen && Marked == other.Marked && Selected == other.Selected && Choices.AsSpan().SequenceEqual(other.Choices.AsSpan());

    /// <summary>Hashes the parts that decide equality.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs with <see cref="Equals(MatchTabRow)"/>.</para>
    /// <para>When to use: By hash sets.</para>
    /// <para>Expected outcome: The same hash for equal rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The hash.</returns>
    public override int GetHashCode() => HashCode.Combine(Name, Label, Value, Tip, Field, IsOpen, Selected);
}
