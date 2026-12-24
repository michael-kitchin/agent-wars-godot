using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the chat panel: the whole screen with it open, typing, a waiting draft and the history.</summary>
/// <remarks>
/// <para>Purpose: Picks a side's tab, writes a fixed sample sentence into the field, and presses Send and Expand as a player would.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a loaded match.</para>
/// <para>Expected outcome: <see cref="TryStage"/> takes one step each frame and returns true once the state stands. Each press happens once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MessageDocShots : IDocShotScene
{
    /// <summary>The sample sentence that the typing and waiting shots show. Code writes it, so no one's words are shown.</summary>
    internal const string SampleText = "Hold the line at the river this turn.";

    private readonly DocShot _shot;
    private int _step;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public MessageDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 3600;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => DocShotParts.Shown<Control>(tree, "Console") is not null && Panel(tree) is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        // The toast that says which saved match was loaded names a scratch file, and it is no part of any picture.
        HideToasts(tree);

        ChatPanel panel = Panel(tree)!;
        if (_shot == DocShot.MessagesWholeScreen)
        {
            return Expanded(tree, panel);
        }

        if (!SideChosen(tree, panel))
        {
            return false;
        }

        switch (_shot)
        {
            case DocShot.MessagesHistory:
                return Expanded(tree, panel);
            case DocShot.MessagesTyping:
                return Typed(panel);
            default:
                return Typed(panel) && Sent(panel);
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.MessagesWholeScreen => null,
        _ => DocShotParts.RectOf(Panel(tree)),
    };

    private static IEnumerable<MapToast> Toasts(SceneTree tree) => tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>();

    private static void HideToasts(SceneTree tree)
    {
        foreach (MapToast toast in Toasts(tree))
        {
            toast.Visible = false;
        }
    }

    private static ChatPanel? Panel(SceneTree tree) => tree.Root.FindChildren("ChatPanel", string.Empty, true, false).OfType<ChatPanel>().FirstOrDefault(panel => panel.IsVisibleInTree());

    // Chooses the first tab of a side, so the field writes to one commander and not to Public.
    private bool SideChosen(SceneTree tree, ChatPanel panel)
    {
        ChatTabButton[] tabs = [.. panel.FindChildren("*", "PanelContainer", true, false).OfType<ChatTabButton>()];
        if (tabs.Length == 0)
        {
            return false;
        }

        if (_step == 0)
        {
            _step = 1;
            ChatTabButton side = tabs.FirstOrDefault(tab => tab.Key.Seat is not null) ?? tabs[0];
            DocShotParts.Click(tree.Root, side.GetGlobalRect().GetCenter());
        }

        return true;
    }

    private bool Typed(ChatPanel panel)
    {
        if (_step == 1)
        {
            _step = 2;
            panel.SetFieldText(SampleText);
        }

        return _step >= 2;
    }

    private bool Sent(ChatPanel panel)
    {
        if (_step == 2)
        {
            _step = 3;
            DocShotParts.Press(panel.FindChild("Send", true, false) as Button ?? throw new InvalidOperationException("The chat panel has no Send button."));
        }

        return panel.FindChild("Staged", true, false) is Control { Visible: true };
    }

    private bool Expanded(SceneTree tree, ChatPanel panel)
    {
        if (_step < 10)
        {
            _step = 10;
            DocShotParts.Press(panel.FindChild("Expand", true, false) as Button ?? throw new InvalidOperationException("The chat panel has no Expand button."));
        }

        _ = tree;
        return panel.FindChild("History", true, false) is Control { Visible: true };
    }
}
