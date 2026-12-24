using AgentWars.Godot.Play;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>Picks Western Europe on the new-game screen's Regional tab, as a player would.</summary>
/// <remarks>
/// <para>Purpose: Several shots start from the Regional tab. The region picker is an option button, so this presses the tab, chooses the region and its signal, and waits for the preview.</para>
/// <para>When to use: One for each shot, asked every frame until it returns true.</para>
/// <para>Expected outcome: True once the preview of Western Europe is drawn. A step that was taken is never taken twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RegionPick
{
    private const string RegionName = "Western Europe";
    private bool _pressed;

    /// <summary>Takes the next step toward the picked region.</summary>
    /// <remarks>
    /// <para>Purpose: Presses Regional, then chooses the region.</para>
    /// <para>When to use: Each frame, once the new-game screen is shown.</para>
    /// <para>Expected outcome: True once the preview shows the region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public bool Step(SceneTree tree)
    {
        if (!_pressed)
        {
            if (DocShotParts.ButtonWithText(tree, "Lobby", "Regional") is not { } tab)
            {
                return false;
            }

            _pressed = true;
            DocShotParts.Press(tab);
            return false;
        }

        OptionButton? picker = DocShotParts.Shown<Control>(tree, "Lobby")?.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().FirstOrDefault(option => Enumerable.Range(0, option.ItemCount).Any(item => option.GetItemText(item) == RegionName));
        if (picker is null)
        {
            return false;
        }

        int index = Enumerable.Range(0, picker.ItemCount).First(item => picker.GetItemText(item) == RegionName);
        if (picker.Selected != index)
        {
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, index);
            return false;
        }

        return tree.Root.FindChild("Preview", true, false) is LobbyPreview { IsDrawn: true };
    }
}
