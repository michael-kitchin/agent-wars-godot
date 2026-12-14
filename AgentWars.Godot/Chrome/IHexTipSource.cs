using AgentWars.Core.Geometry;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Chrome;

/// <summary>What the tip layer asks to show a hex's tooltip.</summary>
/// <remarks>
/// <para>Purpose: The layer owns the timing and the panel, and the match owns what a hex says and when it may speak.</para>
/// <para>When to use: Implemented by the match's hex tips and set on <see cref="TooltipLayer"/>.</para>
/// <para>Expected outcome: Cheap answers each frame, and the text only once the dwell ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface IHexTipSource
{
    /// <summary>Gives the hex that a tooltip may describe now.</summary>
    /// <remarks>
    /// <para>Purpose: Applies every rule that hides the tooltip: a panel, a popup, a drag, or aiming an order.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The hex under the pointer, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HexCell? Candidate();

    /// <summary>Counts the changes of the board that change a tooltip's words.</summary>
    /// <remarks>
    /// <para>Purpose: A tip that is already showing is described again when a new view arrives.</para>
    /// <para>When to use: Each frame while a tip shows.</para>
    /// <para>Expected outcome: A number that grows with each new view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    int Version { get; }

    /// <summary>Gives the flags that name a caption's countries.</summary>
    /// <remarks>
    /// <para>Purpose: A caption's flag codes need the atlas of the match's map.</para>
    /// <para>When to use: When a tip is drawn.</para>
    /// <para>Expected outcome: The atlas, or null before a view arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    FlagAtlas? Flags { get; }

    /// <summary>Describes a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The words of the tooltip.</para>
    /// <para>When to use: Once per hex and version, when the dwell ends.</para>
    /// <para>Expected outcome: A tip, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    TipText? Describe(HexCell cell);
}
