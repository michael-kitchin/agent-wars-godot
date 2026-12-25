using System.Globalization;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Build;

/// <summary>The labels and enabled states of the Build tab's footer buttons.</summary>
/// <remarks>
/// <para>Purpose: A label carries a count exactly when its button can be pressed.</para>
/// <para>When to use: Returned by <see cref="BuildTabFooter.Of"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="EditSelected">The Edit Selected button's label.</param>
/// <param name="EditEnabled">Whether it can be pressed.</param>
/// <param name="SelectAll">The Select All button's label.</param>
/// <param name="SelectAllEnabled">Whether it can be pressed.</param>
public sealed record BuildTabFooterLabels(string EditSelected, bool EditEnabled, string SelectAll, bool SelectAllEnabled);

/// <summary>The rules of the Build tab's footer.</summary>
/// <remarks>
/// <para>Purpose: Each enabled button ends with its count of hexes, and Edit Selected and Select All are the same width, each centered in one of two equal columns. The Godot control only applies what this says.</para>
/// <para>When to use: When the footer is drawn.</para>
/// <para>Expected outcome: The labels and one width for both buttons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildTabFooter
{
    /// <summary>The Edit Selected button's plain label.</summary>
    public const string EditSelectedWord = "Edit Selected";

    /// <summary>The Select All button's plain label.</summary>
    public const string SelectAllWord = "Select All";

    /// <summary>Gives the labels and enabled states of the two buttons.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for both, so a label and its enabled state never disagree.</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: An enabled button reads its word and the count of hexes in parentheses, and a disabled one its plain word. Edit Selected is off during playback.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the state or the model is null.</para>
    /// </remarks>
    /// <param name="state">The tab's choices.</param>
    /// <param name="model">The tab's model.</param>
    /// <param name="playing">Whether a turn plays back.</param>
    public static BuildTabFooterLabels Of(BuildTabState state, BuildTabModel model, bool playing)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(model);
        bool edit = state.CanEditSelected(model) && !playing;
        bool all = state.CanSelectAll(model);
        return new BuildTabFooterLabels(Label(EditSelectedWord, edit, state.EditSelectedCount), edit, Label(SelectAllWord, all, state.SelectAllCount(model)), all);
    }

    private static string Label(string word, bool enabled, int count) => enabled ? string.Create(CultureInfo.InvariantCulture, $"{word} ({count})") : word;

    /// <summary>Gives the width that both buttons take.</summary>
    /// <remarks>
    /// <para>Purpose: The wider label decides, so the two never differ.</para>
    /// <para>When to use: With each button's own natural width.</para>
    /// <para>Expected outcome: The larger of the two, never less than <see cref="ChromeMetrics.ButtonSide"/>. A negative or missing width counts as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">One button's natural width.</param>
    /// <param name="second">The other button's natural width.</param>
    public static double SharedWidth(double first, double second) => Math.Max(ChromeMetrics.ButtonSide, Math.Max(Own(first), Own(second)));

    private static double Own(double width) => double.IsNaN(width) ? 0 : Math.Max(0, width);
}
