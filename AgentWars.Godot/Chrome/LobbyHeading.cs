using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the title of the new-game screen's header.</summary>
/// <remarks>
/// <para>Purpose: A finished match's heading names the winner, and a numbered flag goes beside every seat name. Other headings stay plain text.</para>
/// <para>When to use: By <see cref="LobbyScreen"/> when it renders its header.</para>
/// <para>Expected outcome: A label, or a flag and a label in a row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyHeading
{
    /// <summary>Makes the title control.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the winner's flag before the sentence when the result names a winner.</para>
    /// <para>When to use: Each time the header is made.</para>
    /// <para>Expected outcome: The sentence of the result, or the fallback when no result is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result of a finished match, or null.</param>
    /// <param name="fallback">The sentence to show when there is no result.</param>
    public static Control Of(MatchResultText? result, string fallback)
    {
        Label label = LobbyParts.TitleLabel(result?.Heading ?? fallback);
        if (result?.WinnerSeat is not { } winner)
        {
            return label;
        }

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        var badge = new SeatBadge();
        badge.Show(winner.Number);
        row.AddChild(badge);
        row.AddChild(label);
        return row;
    }
}
