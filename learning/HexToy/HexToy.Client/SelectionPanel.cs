using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>The side panel that describes the selected hex.</summary>
/// <remarks>
/// <para>Purpose: Shows text built by the engine-free logic. It decides nothing.</para>
/// <para>When to use: It sits under the interface layer, with a <c>Details</c> label child.</para>
/// <para>Expected outcome: The label always shows the description of the latest state shown.</para>
/// </remarks>
public sealed partial class SelectionPanel : PanelContainer
{
    /// <summary>The label that holds the description.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every state change.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The panel's <c>Details</c> child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _details = null!;

    public override void _Ready()
    {
        _details = GetNode<Label>("Details");
    }

    /// <summary>Shows the description of a state in the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Refreshes the panel after a state change.</para>
    /// <para>When to use: After every state change.</para>
    /// <para>Expected outcome: The details label holds <see cref="SelectionText.Describe"/> of the state.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The state is null.</exception>
    public void ShowState(BoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _details.Text = SelectionText.Describe(state);
    }
}
