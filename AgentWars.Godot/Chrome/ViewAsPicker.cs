using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The View as dropdown of the top bar.</summary>
/// <remarks>
/// <para>Purpose: An observer looks at every side or as one seat. A knocked-out seat is listed but cannot be chosen.</para>
/// <para>When to use: The top bar holds one and fills it with each view.</para>
/// <para>Expected outcome: Hidden unless there are choices. Raises <see cref="Chosen"/> when the player picks a side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ViewAsPicker : HBoxContainer
{
    /// <summary>The dropdown.</summary>
    private readonly OptionButton _options = new() { Name = "ViewAs", FocusMode = FocusModeEnum.None };

    /// <summary>The seat of each item, by index.</summary>
    private ImmutableArray<SeatId?> _seats = [];

    /// <summary>Raised when the player picks a side. The seat is null for All sides.</summary>
    /// <remarks>
    /// <para>Purpose: The client asks the host to change the observer's view.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised only for a choice that differs from the current one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId?>? Chosen;

    /// <summary>Whether the dropdown is locked.</summary>
    /// <remarks>
    /// <para>Purpose: A replay always shows every side, so its View as reads "All sides, no fog" and cannot be changed.</para>
    /// <para>When to use: Set by the match chrome in replay mode.</para>
    /// <para>Expected outcome: The dropdown is disabled while true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Locked
    {
        get => _options.Disabled;
        set => _options.Disabled = value;
    }

    /// <summary>Builds the label and the dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the controls up once.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Visible = false;
        AddThemeConstantOverride("separation", 6);
        AddChild(new Label { Text = "View as", SizeFlagsVertical = SizeFlags.ShrinkCenter });
        AddChild(_options);
        _options.ItemSelected += index =>
        {
            if (index >= 0 && index < _seats.Length)
            {
                Chosen?.Invoke(_seats[(int)index]);
            }
        };
    }

    /// <summary>Fills the dropdown from a model.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the sides that the observer can look as, and the current one.</para>
    /// <para>When to use: With each view.</para>
    /// <para>Expected outcome: Hidden when the list is empty, which is the case for a seat that plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choices">The choices of the top bar model.</param>
    public void Show(ImmutableArray<ViewAsChoice> choices)
    {
        Visible = !choices.IsDefaultOrEmpty;
        _options.Clear();
        _seats = [.. choices.Select(choice => choice.Seat)];
        foreach (ViewAsChoice choice in choices)
        {
            _options.AddItem(choice.Label);
            _options.SetItemDisabled(_options.ItemCount - 1, !choice.IsEnabled);
            if (choice.IsCurrent)
            {
                _options.Select(_options.ItemCount - 1);
            }
        }
    }
}
