using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The winner's numbered seat flag and the sentence beside it.</summary>
/// <remarks>
/// <para>Purpose: The match-over dialog of a live match and the result panel of a replay show the same line, so it is one control. The flag shows for a winner that the sentence names, and is left out when the sentence says how the viewer placed.</para>
/// <para>When to use: Inside a dialog body or a panel.</para>
/// <para>Expected outcome: The line shows the <see cref="MatchOverText"/> that <see cref="Show"/> was given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchOverLine : HBoxContainer
{
    /// <summary>The numbered flag of the winner.</summary>
    private readonly SeatBadge _badge = new() { Visible = false };

    /// <summary>The sentence.</summary>
    private readonly Label _sentence = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>Creates the line.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the flag and the sentence.</para>
    /// <para>When to use: Once, by the dialog or the panel.</para>
    /// <para>Expected outcome: An empty line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentenceWidth">The least width of the sentence, in pixels.</param>
    public MatchOverLine(float sentenceWidth)
    {
        Alignment = AlignmentMode.Center;
        AddThemeConstantOverride("separation", 10);
        _sentence.CustomMinimumSize = new Vector2(sentenceWidth, 0f);
        _sentence.AddThemeFontSizeOverride("font_size", 14);
        AddChild(_badge);
        AddChild(_sentence);
    }

    /// <summary>Shows a result.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the sentence and the flag.</para>
    /// <para>When to use: When the result is about to show.</para>
    /// <para>Expected outcome: The flag shows the winner's number when there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence and the winner.</param>
    public void Show(MatchOverText text)
    {
        _sentence.Text = text.Heading;
        _badge.Visible = text.Winner is not null;
        if (text.Winner is { } seat)
        {
            _badge.Show(seat.Number);
        }
    }
}
