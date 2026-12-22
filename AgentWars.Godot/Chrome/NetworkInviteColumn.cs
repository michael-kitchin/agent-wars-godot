using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The right column of the multiplayer lobby: who to invite, and the lobby chat.</summary>
/// <remarks>
/// <para>Purpose: Shows the host player the address to hand out (with Copy) once the door is open, or the button that opens it, and gives every player the lobby chat with a line field and Send.</para>
/// <para>When to use: Built once by <see cref="NetworkLobbyScreen"/>, which hands it each lobby state and the addresses that the door has.</para>
/// <para>Expected outcome: Raises one event for each request. The invitation card shows for the host player only. The chat redraws only when its lines changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The nodes belong to the scene tree, which frees them with the screen.")]
internal sealed class NetworkInviteColumn
{
    /// <summary>The column.</summary>
    private readonly VBoxContainer _column = new() { Name = "InviteColumn" };

    /// <summary>The invitation card.</summary>
    private readonly NetworkCard _invite = new("Invite players", "InviteCard") { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };

    /// <summary>The addresses to hand out, one line each.</summary>
    private readonly VBoxContainer _addresses = new() { Name = "InviteAddresses" };

    /// <summary>The sentence under the addresses.</summary>
    private readonly Label _note = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>Opens or closes the door.</summary>
    private readonly Button _door = new() { Name = "DoorButton" };

    /// <summary>The chat lines.</summary>
    private readonly VBoxContainer _chat = new() { Name = "ChatLines" };

    /// <summary>The scroll that holds the chat lines.</summary>
    private readonly ScrollContainer _chatScroll = new() { Name = "ChatScroll", SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    /// <summary>The field of the chat line to send.</summary>
    private readonly LineEdit _line = NetworkFields.Light(new LineEdit { MaxLength = 300, PlaceholderText = "Message the lobby", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Name = "ChatLine" });

    /// <summary>What the chat was last built from.</summary>
    private string _chatSignature = string.Empty;

    /// <summary>The addresses shown now.</summary>
    private IReadOnlyList<string> _shown = [];

    /// <summary>Whether the door is open.</summary>
    private bool _open;

    /// <summary>Whether the chat should scroll to its end on the next frame.</summary>
    private bool _stick;

    /// <summary>Raised when a chat line is sent.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the line to the lobby.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the line, never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? ChatSent;

    /// <summary>Raised when the door button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the dialog of the door while it is closed, and asks to stop letting players in while it is open.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries whether the door is open now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? DoorPressed;

    /// <summary>The column to place in the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen adds it to its columns.</para>
    /// <para>When to use: When the screen is built.</para>
    /// <para>Expected outcome: The column with its cards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control Root => _column;

    /// <summary>Builds the column.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the invitation card and the chat card.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A column that waits for <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkInviteColumn()
    {
        _column.AddThemeConstantOverride("separation", (int)NetworkLobbyColumns.Gap);
        _invite.Visible = false;
        _addresses.AddThemeConstantOverride("separation", 6);
        _invite.Body.AddChild(NetworkFields.Caps("Host address"));
        _invite.Body.AddChild(_addresses);
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _invite.Body.AddChild(_note);
        _door.Pressed += () => DoorPressed?.Invoke(_open);
        _invite.Body.AddChild(_door);
        _column.AddChild(_invite);
        var chatCard = new NetworkCard("Lobby chat", "ChatCard");
        _chat.AddThemeConstantOverride("separation", 8);
        _chat.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _chatScroll.AddChild(_chat);
        chatCard.Body.AddChild(_chatScroll);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(_line);
        var send = new Button { Text = "Send", Name = "Send", CustomMinimumSize = new Vector2(64f, 34f) };
        send.Pressed += SendChat;
        _line.TextSubmitted += _ => SendChat();
        row.AddChild(send);
        chatCard.Body.AddChild(row);
        _column.AddChild(chatCard);
    }

    /// <summary>Shows a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the invitation card to the host player and redraws the chat when its lines changed.</para>
    /// <para>When to use: After each lobby message and each chat line.</para>
    /// <para>Expected outcome: A guest sees the chat only, filling the column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the model made.</param>
    /// <param name="input">The lobby that the view was made from.</param>
    public void Show(HostLobbyView view, LobbyInput input)
    {
        _open = input.HostOpen;
        _invite.Visible = view.Controls.CanOpenDoor;
        _line.Editable = view.Controls.CanChat;
        ShowDoor();
        ShowChat(view.Chat);
    }

    /// <summary>Shows the addresses that the open door has.</summary>
    /// <remarks>
    /// <para>Purpose: The host player copies the address and hands it out.</para>
    /// <para>When to use: When the door opens or closes, and after each lobby state.</para>
    /// <para>Expected outcome: One field with Copy for each address, or a sentence while the door is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="addresses">The addresses with their port, empty while the door is closed.</param>
    public void SetAddresses(IReadOnlyList<string> addresses)
    {
        _shown = addresses;
        ShowDoor();
    }

    /// <summary>Keeps the chat at its newest line.</summary>
    /// <remarks>
    /// <para>Purpose: The scroll bar's range is known only after the lines have a size.</para>
    /// <para>When to use: Called by the screen each frame.</para>
    /// <para>Expected outcome: The chat shows its end after a new line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Tick()
    {
        if (_stick)
        {
            _stick = false;
            _chatScroll.ScrollVertical = (int)_chatScroll.GetVScrollBar().MaxValue;
        }
    }

    /// <summary>Redraws the invitation card from the door's state.</summary>
    /// <remarks>
    /// <para>Purpose: A closed door says that nobody can join yet, and an open one shows where to join.</para>
    /// <para>When to use: When the door's state or the addresses change.</para>
    /// <para>Expected outcome: The button reads Open to players while closed and Stop letting players in while open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowDoor()
    {
        foreach (Node child in _addresses.GetChildren())
        {
            _addresses.RemoveChild(child);
            child.QueueFree();
        }

        bool open = _open && _shown.Count > 0;
        foreach (string address in open ? _shown.Take(3) : [])
        {
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 8);
            var field = NetworkFields.Light(new LineEdit { Text = address, Editable = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Name = "Address" });
            field.AddThemeFontSizeOverride("font_size", 16);
            line.AddChild(field);
            var copy = new Button { Text = "Copy", Name = "CopyAddress", CustomMinimumSize = new Vector2(64f, 34f) };
            copy.Pressed += () => DisplayServer.ClipboardSet(address);
            line.AddChild(copy);
            _addresses.AddChild(line);
        }

        if (!open)
        {
            _addresses.AddChild(NetworkLobbyRows.Small(_open ? "Opening the door…" : "Nobody can join yet. The address shows here once the door is open.", ChromeColors.MutedText));
        }

        _note.Text = open ? "Players on your network, or with your port forwarded, join by this address." : string.Empty;
        _note.Visible = open;
        _door.Text = _open ? OpenToPlayersModel.CloseLabel + "…" : OpenToPlayersModel.OpenLabel + "…";
    }

    /// <summary>Redraws the chat lines when they changed.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the last lines of the lobby's chat, the writer's name above each line.</para>
    /// <para>When to use: After each lobby state.</para>
    /// <para>Expected outcome: One block for each line, and the scroll goes to the end after a new line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    private void ShowChat(ImmutableArray<LobbyChatLineInput> lines)
    {
        string signature = string.Join('\n', lines.Select(line => line.From + "\u0001" + line.Text));
        if (string.Equals(signature, _chatSignature, StringComparison.Ordinal))
        {
            return;
        }

        _chatSignature = signature;
        foreach (Node child in _chat.GetChildren())
        {
            _chat.RemoveChild(child);
            child.QueueFree();
        }

        foreach (LobbyChatLineInput line in lines)
        {
            var block = new VBoxContainer();
            block.AddThemeConstantOverride("separation", 0);
            block.AddChild(NetworkLobbyRows.Small(line.From, ChromeColors.MutedText));
            var text = new Label { Text = line.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddThemeFontSizeOverride("font_size", 15);
            block.AddChild(text);
            _chat.AddChild(block);
        }

        _stick = true;
    }

    /// <summary>Sends the chat line.</summary>
    /// <remarks>
    /// <para>Purpose: Enter and Send do the same.</para>
    /// <para>When to use: When either is pressed.</para>
    /// <para>Expected outcome: Raises <see cref="ChatSent"/> for a line with text and clears the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendChat()
    {
        string text = _line.Text.Trim();
        if (text.Length > 0)
        {
            ChatSent?.Invoke(text);
            _line.Text = string.Empty;
        }
    }
}
