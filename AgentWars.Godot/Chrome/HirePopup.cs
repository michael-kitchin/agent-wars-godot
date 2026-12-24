using AgentWars.Core.Edits;
using AgentWars.Presentation.Build;
using Godot;
using static AgentWars.Godot.Chrome.BuildPopupParts;

namespace AgentWars.Godot.Chrome;

/// <summary>The popup of a hex that only hires.</summary>
/// <remarks>
/// <para>Purpose: A hex that cannot build, such as one nobody holds, opens the hire panel alone, without tabs, as the reference does. It shows a note when the panel cannot be loaded.</para>
/// <para>When to use: The chrome opens one when a Hire marker is pressed.</para>
/// <para>Expected outcome: A panel 280 pixels wide that raises <see cref="CloseRequested"/> and <see cref="EditMade"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HirePopup : PanelContainer
{
    /// <summary>Builds the popup.</summary>
    /// <remarks>
    /// <para>Purpose: A close row and the hire panel.</para>
    /// <para>When to use: When a Hire marker opens it or a view changes it.</para>
    /// <para>Expected outcome: The popup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The panel's model, or null when the hiring information could not be loaded.</param>
    public HirePopup(HirePanelModel? model)
    {
        Name = "HirePopup";
        Frame(this, WideWidth);
        var content = new VBoxContainer { Name = "Content" };
        content.AddThemeConstantOverride("separation", 0);
        content.AddChild(CloseRow(() => CloseRequested?.Invoke(), BuildPopupTexts.Close));
        content.AddChild(Gap(4f));
        if (model is null)
        {
            content.AddChild(Note(HireTexts.ViewFailed));
        }
        else
        {
            var panel = new HirePanel(model);
            panel.EditMade += edit => EditMade?.Invoke(edit);
            content.AddChild(panel);
        }

        AddChild(content);
    }

    /// <summary>Raised when the close control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome closes the popup.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Raised when a hire order is placed or removed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the edit to the host.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit>? EditMade;
}
