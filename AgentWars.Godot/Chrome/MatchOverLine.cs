using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The winner's numbered seat flag and the sentence beside it.</summary>
/// <remarks>
/// <para>Purpose: The result panel of a replay shows the same heading as the live match's result screen, but with the winner's flag beside it. The flag shows for a winner that the sentence names, and is left out when the sentence says how the viewer placed.</para>
/// <para>When to use: Inside a dialog body or a panel.</para>
/// <para>Expected outcome: The line shows the <see cref="MatchOverText"/> that <see cref="Show"/> was given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchOverLine : HBoxContainer
{
    /// <summary>The numbered flag of the winner.</summary>
    private readonly SeatBadge _badge = new() { Visible = false };

    /// <summary>The font size of the sentence.</summary>
    private const int SentenceFontSize = 14;

    /// <summary>The widest the sentence may be before it wraps, in pixels.</summary>
    private readonly float _sentenceWidth;

    /// <summary>The sentence.</summary>
    private readonly Label _sentence = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>Creates the line.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the flag and the sentence.</para>
    /// <para>When to use: Once, by the dialog or the panel.</para>
    /// <para>Expected outcome: An empty line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentenceWidth">The widest the sentence may be before it wraps, in pixels.</param>
    public MatchOverLine(float sentenceWidth)
    {
        _sentenceWidth = sentenceWidth;
        Alignment = AlignmentMode.Center;
        AddThemeConstantOverride("separation", 10);
        _sentence.AddThemeFontSizeOverride("font_size", SentenceFontSize);
        AddChild(_badge);
        AddChild(_sentence);
    }

    /// <summary>Shows a result.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the sentence and the flag.</para>
    /// <para>When to use: When the result is about to show.</para>
    /// <para>Expected outcome: The flag shows the winner's number when there is one. The sentence is as wide as its words, up to the widest allowed, so the flag stands next to it and a short sentence leaves no gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence and the winner.</param>
    public void Show(MatchOverText text)
    {
        _sentence.Text = text.Heading;
        float words = _sentence.GetThemeFont("font").GetStringSize(text.Heading, HorizontalAlignment.Left, -1f, SentenceFontSize).X;
        _sentence.CustomMinimumSize = new Vector2(Mathf.Min(_sentenceWidth, Mathf.Ceil(words) + 1f), 0f);
        _badge.Visible = text.Winner is not null;
        if (text.Winner is { } seat)
        {
            _badge.Show(seat.Number);
        }
    }
}
