using AgentWars.Presentation.Network;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The dialog where the host player opens the door of the lobby to other players.</summary>
/// <remarks>
/// <para>Purpose: Asks for the port and a password, shows what the choice means for the network, and starts or stops the listener only when its one button is pressed. Every word and rule comes from <see cref="OpenToPlayersModel"/>.</para>
/// <para>When to use: Built once by <see cref="HostLobbyBar"/> and opened by its Open to players button.</para>
/// <para>Expected outcome: Raises <see cref="OpenRequested"/> with the port and the password, or <see cref="CloseRequested"/>. The password never leaves the field except in that event, and is never written anywhere else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class OpenToPlayersDialog : ModalDialog
{
    /// <summary>The field of the port.</summary>
    private readonly LineEdit _port = new() { Text = "47800", MaxLength = 5, CustomMinimumSize = new Vector2(0f, 32f), Name = "Port" };

    /// <summary>The field of the password, whose letters are never shown.</summary>
    private readonly LineEdit _password = new() { Secret = true, MaxLength = 128, PlaceholderText = "Password, if you want one", CustomMinimumSize = new Vector2(0f, 32f), Name = "Password" };

    /// <summary>The words about the firewall and the router.</summary>
    private readonly Label _firewall = Copy();

    /// <summary>The warning about a door with no password.</summary>
    private readonly Label _warning = Copy();

    /// <summary>The addresses that other players can use, each with its Copy button.</summary>
    private readonly VBoxContainer _addresses = new() { Name = "Addresses" };

    /// <summary>The sentence about the door's state or a refusal.</summary>
    private readonly Label _status = Copy();

    /// <summary>The note that closing the door shuts everyone out.</summary>
    private readonly Label _closing = Copy();

    /// <summary>The button that opens or closes the door.</summary>
    private readonly Button _press = DialogButton("Open to players", "OpenDoor");

    /// <summary>The button that leaves the dialog.</summary>
    private readonly Button _done = DialogButton("Done", "Done");

    /// <summary>The state that the host flow last gave.</summary>
    private OpenToPlayersInput _input = new() { Port = string.Empty, Password = string.Empty, Phase = OpenToPlayersPhase.Closed, Addresses = [], ThisComputerOnly = false, Warning = string.Empty, FailureText = null };

    /// <summary>Raised when the host player presses the button while the door is shut.</summary>
    /// <remarks>
    /// <para>Purpose: Only this press starts the listener.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The port and the password as typed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, string>? OpenRequested;

    /// <summary>Raised when the host player presses the button while the door is open.</summary>
    /// <remarks>
    /// <para>Purpose: Stops letting players in.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Builds the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the fields, the notes and the two buttons.</para>
    /// <para>When to use: Once, when the lobby bar is made.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OpenToPlayersDialog()
    {
        Name = "OpenToPlayersDialog";
        Body.AddChild(Heading("Open to players"));
        Body.AddChild(Field("Port", _port));
        Body.AddChild(Field("Password", _password));
        Body.AddChild(_warning);
        Body.AddChild(_firewall);
        Body.AddChild(_addresses);
        Body.AddChild(_status);
        Body.AddChild(_closing);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(_press);
        row.AddChild(_done);
        Body.AddChild(row);
        _port.TextChanged += _ => Redraw();
        _password.TextChanged += _ => Redraw();
        _press.Pressed += OnPress;
        _done.Pressed += Close;
        _status.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));

        // The first view comes from the model too, so a dialog opened before the host flow reports shows its notes, and its width, from the start.
        Redraw();
    }

    /// <summary>Shows the door's state.</summary>
    /// <remarks>
    /// <para>Purpose: The host flow reports when the door opened, failed or closed.</para>
    /// <para>When to use: After each answer of the host.</para>
    /// <para>Expected outcome: The fields keep what was typed and the rest follows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The door's phase.</param>
    /// <param name="addresses">The addresses of this computer, which show while the door is open.</param>
    /// <param name="thisComputerOnly">Whether the launch option limits the door to this computer.</param>
    /// <param name="problem">The sentence of a refusal, or null.</param>
    public void Apply(OpenToPlayersPhase phase, IReadOnlyList<string> addresses, bool thisComputerOnly, string? problem)
    {
        _input = new OpenToPlayersInput { Port = _port.Text, Password = _password.Text, Phase = phase, Addresses = addresses, ThisComputerOnly = thisComputerOnly, Warning = AgentWars.Host.Protocol.ConnectionWarning.Text, FailureText = problem };
        Redraw();
    }

    /// <summary>Draws the dialog from the model's view.</summary>
    /// <remarks>
    /// <para>Purpose: One place that turns the model's view into controls.</para>
    /// <para>When to use: After each key and each state.</para>
    /// <para>Expected outcome: The notes, the addresses and the button follow the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(_input with { Port = _port.Text, Password = _password.Text });
        _port.Editable = view.FieldsEditable;
        _password.Editable = view.FieldsEditable;
        _warning.Text = view.WarningStrong ? view.Warning : string.Empty;
        _warning.Visible = view.WarningStrong;
        _firewall.Text = view.PortProblem ?? view.PasswordProblem ?? view.FirewallNote;
        _status.Text = view.Status ?? string.Empty;
        _status.Visible = view.Status is not null;
        _closing.Text = view.ClosingNote ?? string.Empty;
        _closing.Visible = view.ClosingNote is not null;
        _press.Text = view.ButtonLabel;
        _press.Disabled = !view.CanPress;
        _addresses.FreeChildren();

        foreach (AddressLine line in view.Addresses)
        {
            var item = new HBoxContainer();
            item.AddThemeConstantOverride("separation", 8);
            item.AddChild(new Label { Text = line.Text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
            var copy = new Button { Text = "Copy", Name = "Copy" };
            copy.Pressed += () => DisplayServer.ClipboardSet(line.Text);
            item.AddChild(copy);
            _addresses.AddChild(item);
        }
    }

    /// <summary>Opens or closes the door, from the button.</summary>
    /// <remarks>
    /// <para>Purpose: The one press that changes the listener.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: One of the two events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnPress()
    {
        if (_input.Phase == OpenToPlayersPhase.Open)
        {
            CloseRequested?.Invoke();
        }
        else if (int.TryParse(_port.Text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port) && port is >= 1 and <= 65535)
        {
            OpenRequested?.Invoke(port, _password.Text);
        }
    }

    /// <summary>Puts a label before a field.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the dialog's rows alike.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A box with a small label and the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="field">The field.</param>
    private static VBoxContainer Field(string label, LineEdit field)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        var text = new Label { Text = label };
        text.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(text);
        box.AddChild(field);
        return box;
    }
}
