using System.Collections.Immutable;
using AgentWars.Presentation.Chat;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The row of tabs at the top of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Public first and then one tab for each other side, each with its numbered flag, name and unread count.</para>
/// <para>When to use: Inside <see cref="ChatPanel"/>, refilled with each change of the content.</para>
/// <para>Expected outcome: A row that wraps onto a second line when the tabs do not fit, so no tab and no count is hidden.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChatTabRow : HFlowContainer
{
    /// <summary>Raised when a tab is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The model chooses the tab.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the tab's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? Chosen;

    /// <summary>Makes an empty row.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the gaps.</para>
    /// <para>When to use: When the panel is built.</para>
    /// <para>Expected outcome: A row with 4 px between tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatTabRow()
    {
        Name = "Tabs";
        AddThemeConstantOverride("h_separation", 4);
        AddThemeConstantOverride("v_separation", 4);
    }

    /// <summary>Draws the tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the tabs with the current ones.</para>
    /// <para>When to use: When the content changes.</para>
    /// <para>Expected outcome: One tab for each entry, the chosen one marked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tabs">The tabs, in order.</param>
    /// <param name="chosen">The chosen tab.</param>
    public void Fill(ImmutableArray<ChatTab> tabs, ChatTabKey? chosen)
    {
        ChatTabKey? focused = GetChildren().OfType<ChatTabButton>().FirstOrDefault(button => button.HasFocus())?.Key;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        Visible = !tabs.IsDefaultOrEmpty;
        foreach (ChatTab tab in tabs)
        {
            var button = new ChatTabButton(tab, chosen == tab.Key);
            button.Pressed += () => Chosen?.Invoke(tab.Key);
            AddChild(button);
            if (focused == tab.Key)
            {
                button.CallDeferred(Control.MethodName.GrabFocus);
            }
        }
    }

    /// <summary>Gives the tab buttons, left to right.</summary>
    /// <remarks>
    /// <para>Purpose: The panel chains them into its keyboard order.</para>
    /// <para>When to use: After the row was filled.</para>
    /// <para>Expected outcome: One control for each tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<Control> Buttons() => GetChildren().OfType<ChatTabButton>();
}
