namespace AgentWars.Presentation.Forms;

/// <summary>Where one row's label sits and how tall the row is.</summary>
/// <remarks>
/// <para>Purpose: Gives the container the vertical numbers it needs for one pair.</para>
/// <para>When to use: Read from <see cref="FormLayout.Rows"/>, in the order of the input rows.</para>
/// <para>Expected outcome: The label's first line is level with the middle of the control's first line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Row">The row's index in the input list.</param>
/// <param name="LabelTop">The label's offset from the top of its row.</param>
/// <param name="LabelLines">The lines the label takes in its column, or 0 for a self-labelled check.</param>
/// <param name="ControlWidth">The control's solved width: its kind width, the control column for a read-only value, or its own for a self-labelled check.</param>
/// <param name="Height">The row's height: the control, or the label's lines if they are taller.</param>
public sealed record FormRowPlace(int Row, float LabelTop, int LabelLines, float ControlWidth, float Height);
