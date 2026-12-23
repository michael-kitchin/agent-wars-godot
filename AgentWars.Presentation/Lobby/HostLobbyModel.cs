using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Text;

namespace AgentWars.Presentation.Lobby;

/// <summary>Works out the multiplayer lobby for one client.</summary>
/// <remarks>
/// <para>Purpose: Words the seat rows, options, footer and invite notes, and decides which controls each role has, so that the lobby screen holds no rule. The host, a guest and a dedicated host's players all use it.</para>
/// <para>When to use: Each time a lobby state or a chat line arrives.</para>
/// <para>Expected outcome: A <see cref="HostLobbyView"/>. The host still checks every request, so a flag here only hides or disables a control.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HostLobbyModel
{
    /// <summary>The title of the screen.</summary>
    public const string Title = "Multiplayer lobby";

    /// <summary>The label of the Start button.</summary>
    public const string StartLabel = "Start game";

    /// <summary>The right side of the bottom line.</summary>
    public const string Hint = "A player who drops can rejoin the same seat.";

    /// <summary>The note about AI commanders.</summary>
    public const string AiNote = "AI seats run on the host's OpenRouter key and machine. Other players never need a key. What each AI commander costs shows on the Command and Players tabs for everyone.";

    /// <summary>The footer a player without control reads while the match is not started.</summary>
    public const string WaitingForHost = "Waiting for the host to start the game";

    /// <summary>The footer a player without control reads on a dedicated host.</summary>
    public const string WaitingForControl = "Waiting for the player in control to start the game";

    /// <summary>The footer when nothing holds Start back.</summary>
    public const string ReadyToStart = "Everyone is ready";

    /// <summary>The most chat lines shown, which is also what the host keeps.</summary>
    public const int MaxChatLines = 100;

    /// <summary>Works out the view.</summary>
    /// <remarks>
    /// <para>Purpose: One place for every rule of the lobby screen.</para>
    /// <para>When to use: Whenever the screen needs to draw.</para>
    /// <para>Expected outcome: The view for this client's role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The lobby as the host described it.</param>
    public static HostLobbyView Of(LobbyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        bool hostEdits = input.YouHost && !input.Dedicated;
        ImmutableArray<string> waits = LobbyWaiting.Describe(input.Waits, input.Dedicated);
        bool startEnabled = input.YouControl && input.CanStart;
        LobbyRoleControls controls = new LobbyRoleControls
        {
            CanChangeMap = hostEdits && !input.Loaded,
            CanChangeOptions = hostEdits && !input.Loaded,
            CanEditSeats = hostEdits,
            CanOpenDoor = hostEdits,
            CanLoad = hostEdits && !input.Loaded,
            CanStart = input.YouControl,
            CanChat = true,
            CanLeave = true,
        };
        return new HostLobbyView
        {
            Title = Title,
            Role = input.Dedicated ? "Dedicated host" : input.YouHost ? "You are hosting" : "Joined",
            SeatsHeader = SeatsHeader(input, hostEdits),
            Rows = LobbySeatRows.Of(input),
            Options = Options(input, controls.CanChangeOptions),
            DefaultsNote = controls.CanChangeOptions ? HumanOptionTexts.DefaultsNote : null,
            AiNote = input.Seats.Any(seat => seat.Kind == LobbySeatKindInput.Ai) ? AiNote : null,
            WaitSentences = waits,
            Footer = Footer(input, waits),
            StartLabel = StartLabel,
            StartEnabled = startEnabled,
            StartQuestion = startEnabled && input.StartNeedsConfirmation ? LobbyWaiting.ConfirmQuestion(input.Waits, input.Loaded) : null,
            StatusLine = StatusLine(input),
            Hint = Hint,
            Chat = [.. input.Chat.TakeLast(MaxChatLines)],
            Controls = controls,
            AddSeat = AddSeatOf(input, hostEdits),
            ForcesRows = HostLobbySetup.Forces(input.Settings.Setup),
            GameRows = HostLobbySetup.Game(input.Settings.Setup),
        };
    }

    private static string SeatsHeader(LobbyInput input, bool hostEdits)
    {
        LobbySeatInput[] open = [.. input.Seats.Where(seat => seat.Kind != LobbySeatKindInput.Closed)];
        int filled = open.Count(seat => seat.Kind == LobbySeatKindInput.Ai || (seat.Presence != LobbyPresenceInput.Open && seat.PlayerName is not null));
        string count = string.Create(CultureInfo.InvariantCulture, $"{filled} of {open.Length} filled");
        return hostEdits ? count + " · Host sets AI seats" : count;
    }

    private static string Footer(LobbyInput input, ImmutableArray<string> waits)
    {
        if (!input.YouControl)
        {
            return input.Dedicated ? WaitingForControl : WaitingForHost;
        }

        return waits.Length > 0 ? string.Join(". ", waits) + "." : ReadyToStart;
    }

    private static string StatusLine(LobbyInput input)
    {
        int humans = input.Seats.Count(seat => seat.Kind == LobbySeatKindInput.Human);
        int ais = input.Seats.Count(seat => seat.Kind == LobbySeatKindInput.Ai);
        string door = input.HostOpen ? "Lobby open" : "Lobby closed to new players";
        return string.Create(CultureInfo.InvariantCulture, $"{door} · {humans} {Counted.Word(humans, "human", "humans")} · {ais} AI · {input.MapName}");
    }

    private static ImmutableArray<HostLobbyOptionRow> Options(LobbyInput input, bool editable)
    {
        LobbySettingsInput set = input.Settings;
        ImmutableArray<HostLobbyOptionRow>.Builder rows = ImmutableArray.CreateBuilder<HostLobbyOptionRow>();
        rows.Add(Choice(set, "TurnTimer", HumanOptionTexts.TurnTimerLabel, HumanOptionTexts.TurnTimerValue(set.TurnTimerMinutes), HumanOptionTexts.TurnTimerTip, editable));
        rows.Add(Choice(set, "Battles", HumanOptionTexts.BattlesLabel, HumanOptionTexts.BattlesValue(set.Battles), HumanOptionTexts.BattlesTip, editable));
        if (set.Battles == HumanBattles.Every)
        {
            rows.Add(Choice(set, "HumanBeatLimit", HumanOptionTexts.HumanBeatLimitLabel, HumanOptionTexts.HumanBeatLimitValue(set.HumanBeatLimit), HumanOptionTexts.HumanBeatLimitTip, editable));
        }

        rows.Add(Choice(set, "PlayerDrops", HumanOptionTexts.PlayerDropsLabel, HumanOptionTexts.DropsValue(set.PlayerDrops), HumanOptionTexts.PlayerDropsTip, editable));
        rows.Add(Choice(set, "Pause", HumanOptionTexts.PauseLabel, HumanOptionTexts.PauseValue(set.PauseOnDisconnect), HumanOptionTexts.PauseTip, editable));
        rows.Add(Choice(set, "KnockedOutSee", HumanOptionTexts.KnockedOutSeeLabel, HumanOptionTexts.KnockedOutValue(set.KnockedOutSee), HumanOptionTexts.KnockedOutSeeTip, editable));
        rows.Add(new("KnockedOutMessage", AgreementTexts.KnockedOutLabel, HumanOptionTexts.OnOff(set.KnockedOutMayMessage), AgreementTexts.KnockedOutTip, editable, true));
        rows.Add(new("RevealDirect", AgreementTexts.RevealLabel, HumanOptionTexts.OnOff(set.RevealDirectMessages), AgreementTexts.RevealTip, editable, true));
        return rows.ToImmutable();
    }

    /// <summary>Makes an option row that is a drop-down for the host player.</summary>
    /// <remarks>
    /// <para>Purpose: Each row carries the words of every choice and the current one, so that the screen needs no rule of its own.</para>
    /// <para>When to use: By <see cref="Options"/>.</para>
    /// <para>Expected outcome: A new row with its choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="set">The settings.</param>
    /// <param name="key">The row's key.</param>
    /// <param name="label">The label.</param>
    /// <param name="value">The value in words.</param>
    /// <param name="tip">The tip.</param>
    /// <param name="editable">Whether this client may edit.</param>
    private static HostLobbyOptionRow Choice(LobbySettingsInput set, string key, string label, string value, string tip, bool editable) =>
        new(key, label, value, tip, editable, true) { Choices = HostOptionCycle.Labels(key), Selected = HostOptionCycle.Selected(key, set) };

    /// <summary>Makes the Add a seat control.</summary>
    /// <remarks>
    /// <para>Purpose: The host player opens one more seat, up to the most that the map takes.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Null for a client that may not edit seats or for a saved match, else a row that is enabled while a closed seat is left and the map takes another side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The lobby.</param>
    /// <param name="hostEdits">Whether this client is the host player of a lobby with a player.</param>
    private static AddSeatRow? AddSeatOf(LobbyInput input, bool hostEdits)
    {
        if (!hostEdits || input.Loaded)
        {
            return null;
        }

        int closed = input.Seats.FirstOrDefault(seat => seat.Kind == LobbySeatKindInput.Closed)?.Number ?? 0;
        int open = input.Seats.Count(seat => seat.Kind != LobbySeatKindInput.Closed);
        string label = input.MaxSides > 0 ? string.Create(CultureInfo.InvariantCulture, $"Add a seat ({input.MaxSides} is the most)") : "Add a seat";
        return new AddSeatRow(label, closed > 0 && (input.MaxSides == 0 || open < input.MaxSides), closed);
    }
}
