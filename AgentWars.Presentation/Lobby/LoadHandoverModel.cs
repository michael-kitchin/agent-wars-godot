using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;

namespace AgentWars.Presentation.Lobby;

/// <summary>What the host player decides for one seat of a saved match that is opened in a lobby.</summary>
/// <remarks>
/// <para>Purpose: Names the three things that can happen to a seat when a saved match opens in the host's lobby.</para>
/// <para>When to use: By <see cref="LoadHandoverModel"/> and the dialog that shows its rows.</para>
/// <para>Expected outcome: One value for each seat row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LoadSeatChoice
{
    /// <summary>The host player takes the seat.</summary>
    Me,

    /// <summary>The seat is held by a human who can take it in the lobby.</summary>
    OpenHuman,

    /// <summary>An AI commander plays the seat.</summary>
    Ai,
}

/// <summary>One row of the dialog that opens a saved match.</summary>
/// <remarks>
/// <para>Purpose: Gives the dialog a label and the choices that make sense for the seat.</para>
/// <para>When to use: Built by <see cref="LoadHandoverModel.Rows"/>.</para>
/// <para>Expected outcome: The seat's number, its label, the choices in the order that the drop-down lists them, and the choice shown first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number from 1.</param>
/// <param name="Label">The text of the row.</param>
/// <param name="Choices">The choices in drop-down order.</param>
/// <param name="Default">The choice shown first.</param>
public sealed record LoadDialogRow(int Seat, string Label, ImmutableArray<LoadSeatChoice> Choices, LoadSeatChoice Default);

/// <summary>The seats to hand over and the seat that the host player takes, as the dialog decided.</summary>
/// <remarks>
/// <para>Purpose: The loader's own words: seats that go to the AI, seats that go to humans, and the host's seat.</para>
/// <para>When to use: After the host player confirms the dialog.</para>
/// <para>Expected outcome: Numbers from 1, with no seat in both lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ToAi">The human-held seats that an AI commander takes over.</param>
/// <param name="ToHuman">The AI seats that humans take over.</param>
/// <param name="HostSeat">The seat the host player takes, or null for none.</param>
public sealed record LoadHandover(ImmutableArray<int> ToAi, ImmutableArray<int> ToHuman, int? HostSeat);

/// <summary>Builds the rows of the saved-match dialog and turns its answers into a handover.</summary>
/// <remarks>
/// <para>Purpose: Keeps the rules of who sits where when a match is opened in a lobby out of the dialog's nodes, so they can be tested.</para>
/// <para>When to use: When a saved match is picked in the host's lobby, and when <c>host=on</c> comes with <c>load=</c>.</para>
/// <para>Expected outcome: A row for each seat that is still in the game. The first human-held seat defaults to Me and other human seats to an open human seat, AI seats keep their commander, and only one seat is Me at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LoadHandoverModel
{
    /// <summary>The text of the dialog's subtitle.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which match was picked, without naming the file.</para>
    /// <para>When to use: For the line under the dialog's heading.</para>
    /// <para>Expected outcome: The turn and the map's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    /// <param name="mapName">The map's display name.</param>
    public static string Subtitle(MatchFileHeader header, string mapName)
    {
        ArgumentNullException.ThrowIfNull(header);
        return string.Create(CultureInfo.InvariantCulture, $"Turn {header.TurnNumber} · {mapName}");
    }

    /// <summary>The label of a choice in the drop-down.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the dialog and its tests.</para>
    /// <para>When to use: When a drop-down is filled.</para>
    /// <para>Expected outcome: The words of the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    /// <param name="wasHuman">Whether the seat was held by a human in the file.</param>
    public static string TextOf(LoadSeatChoice choice, bool wasHuman) => choice switch
    {
        LoadSeatChoice.Me => "Me",
        LoadSeatChoice.OpenHuman => "Open human seat",
        _ => wasHuman ? "Play as AI" : "AI commander",
    };

    /// <summary>Says whether a solo load must ask which seat this player takes.</summary>
    /// <remarks>
    /// <para>Purpose: The client plays one human seat, so a file with several active human seats needs a choice. A file with one or none loads at once, as <c>load=</c> does, and a seat that a person held stays AI.</para>
    /// <para>When to use: After a file is inspected, before the match is loaded.</para>
    /// <para>Expected outcome: True when more than one active human seat exists.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    public static bool NeedsSoloChoice(MatchFileHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        return header.Seats.Count(seat => seat.IsActive && seat.Kind == SeatKind.Human) > 1;
    }

    /// <summary>Builds the rows of the seat dialog for solo play.</summary>
    /// <remarks>
    /// <para>Purpose: Lets this player keep one seat and hand the other human seats to the AI.</para>
    /// <para>When to use: When <see cref="NeedsSoloChoice"/> is true.</para>
    /// <para>Expected outcome: A row for each active human seat and each active AI seat that a person held. Each offers Me and Play as AI only, with Me on the first active human seat as the default and the AI elsewhere.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    public static ImmutableArray<LoadDialogRow> SoloRows(MatchFileHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        int firstHuman = header.Seats.Where(seat => seat.IsActive && seat.Kind == SeatKind.Human).Select(seat => seat.Id.Number).DefaultIfEmpty(0).Min();
        return
        [
            .. header.Seats
                .Where(seat => seat.IsActive && (seat.Kind == SeatKind.Human || seat.WasHuman))
                .Select(seat =>
                {
                    bool human = seat.Kind == SeatKind.Human;
                    string? name = string.IsNullOrWhiteSpace(seat.Nickname) ? null : seat.Nickname;
                    return new LoadDialogRow(seat.Id.Number, SeatName(seat, name), human ? [LoadSeatChoice.Me, LoadSeatChoice.Ai] : [LoadSeatChoice.Ai, LoadSeatChoice.Me], human && seat.Id.Number == firstHuman ? LoadSeatChoice.Me : LoadSeatChoice.Ai);
                }),
        ];
    }

    /// <summary>Says whether the solo choices may be confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: This player takes exactly one seat.</para>
    /// <para>When to use: Each time a choice changes.</para>
    /// <para>Expected outcome: True with exactly one <see cref="LoadSeatChoice.Me"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choices">The choice of each row of <see cref="SoloRows"/>.</param>
    public static bool SoloConfirmable(ImmutableArray<LoadSeatChoice> choices) => choices.Count(choice => choice == LoadSeatChoice.Me) == 1;

    /// <summary>Turns the solo choices into the seats to hand over.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the rows of <see cref="SoloRows"/>, which are not the rows of <see cref="Rows"/>, so the choices meet the right seats.</para>
    /// <para>When to use: When the player confirms.</para>
    /// <para>Expected outcome: A human seat that is not <c>Me</c> goes to the AI, and an AI seat that a person held and is <c>Me</c> goes to a human. The host seat is the one that is <c>Me</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    /// <param name="choices">The choice of each row of <see cref="SoloRows"/>.</param>
    public static LoadHandover SoloResolve(MatchFileHeader header, ImmutableArray<LoadSeatChoice> choices)
    {
        ImmutableArray<LoadDialogRow> rows = SoloRows(header);
        List<int> toAi = [];
        List<int> toHuman = [];
        int? host = null;
        for (int index = 0; index < rows.Length && index < choices.Length; index++)
        {
            bool human = header.Seats.First(candidate => candidate.Id.Number == rows[index].Seat).Kind == SeatKind.Human;
            bool mine = choices[index] == LoadSeatChoice.Me;
            host = mine ? rows[index].Seat : host;
            if (human && !mine)
            {
                toAi.Add(rows[index].Seat);
            }
            else if (!human && mine)
            {
                toHuman.Add(rows[index].Seat);
            }
        }

        return new LoadHandover([.. toAi], [.. toHuman], host);
    }

    /// <summary>Builds a row for each seat that is still in the game.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who held each seat and what may become of it.</para>
    /// <para>When to use: When the dialog opens.</para>
    /// <para>Expected outcome: Human-held seats offer Me, an open human seat and Play as AI. An AI seat that a person held before offers its commander, Me and an open human seat, and an AI seat that no person ever held offers only its commander, because the loader gives back only seats that a person held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    public static ImmutableArray<LoadDialogRow> Rows(MatchFileHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        ImmutableArray<MatchFileSeat> live = [.. header.Seats.Where(seat => seat.IsActive)];
        int firstHuman = live.Where(seat => seat.Kind == SeatKind.Human).Select(seat => seat.Id.Number).DefaultIfEmpty(0).Min();
        return
        [
            .. live.Select(seat =>
            {
                bool human = seat.Kind == SeatKind.Human;
                string? name = string.IsNullOrWhiteSpace(seat.Nickname) ? null : seat.Nickname;
                ImmutableArray<LoadSeatChoice> choices = human
                    ? [LoadSeatChoice.Me, LoadSeatChoice.OpenHuman, LoadSeatChoice.Ai]
                    : seat.WasHuman
                        ? [LoadSeatChoice.Ai, LoadSeatChoice.Me, LoadSeatChoice.OpenHuman]
                        : [LoadSeatChoice.Ai];
                LoadSeatChoice first = !human ? LoadSeatChoice.Ai : seat.Id.Number == firstHuman ? LoadSeatChoice.Me : LoadSeatChoice.OpenHuman;
                return new LoadDialogRow(seat.Id.Number, SeatName(seat, name), choices, first);
            }),
        ];
    }

    /// <summary>Gives the choices after one row changed.</summary>
    /// <remarks>
    /// <para>Purpose: Only one seat can be the host player's, so choosing Me on a row sends the row that had it back to its other choice.</para>
    /// <para>When to use: When a drop-down changes.</para>
    /// <para>Expected outcome: The new choices, with at most one Me.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    /// <param name="choices">The choices now, one for each row.</param>
    /// <param name="index">The row that changed.</param>
    /// <param name="choice">Its new choice.</param>
    public static ImmutableArray<LoadSeatChoice> With(ImmutableArray<LoadDialogRow> rows, ImmutableArray<LoadSeatChoice> choices, int index, LoadSeatChoice choice)
    {
        ImmutableArray<LoadSeatChoice>.Builder next = choices.ToBuilder();
        next[index] = choice;
        if (choice == LoadSeatChoice.Me)
        {
            for (int other = 0; other < next.Count; other++)
            {
                if (other != index && next[other] == LoadSeatChoice.Me)
                {
                    next[other] = rows[other].Choices.First(candidate => candidate != LoadSeatChoice.Me);
                }
            }
        }

        return next.ToImmutable();
    }

    /// <summary>Turns the dialog's answers into the lists that the loader takes.</summary>
    /// <remarks>
    /// <para>Purpose: A human-held seat that is not Me or open goes to the AI, and an AI seat that is Me or open goes to a human.</para>
    /// <para>When to use: When the host player presses Open lobby.</para>
    /// <para>Expected outcome: The handover, with the seat of Me when there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    /// <param name="choices">The choice for each row of <see cref="Rows"/>.</param>
    public static LoadHandover Resolve(MatchFileHeader header, ImmutableArray<LoadSeatChoice> choices)
    {
        ImmutableArray<LoadDialogRow> rows = Rows(header);
        List<int> toAi = [];
        List<int> toHuman = [];
        int? host = null;
        for (int index = 0; index < rows.Length && index < choices.Length; index++)
        {
            MatchFileSeat seat = header.Seats.First(candidate => candidate.Id.Number == rows[index].Seat);
            bool human = seat.Kind == SeatKind.Human;
            LoadSeatChoice choice = choices[index];
            host = choice == LoadSeatChoice.Me ? rows[index].Seat : host;
            if (human && choice == LoadSeatChoice.Ai)
            {
                toAi.Add(rows[index].Seat);
            }
            else if (!human && choice != LoadSeatChoice.Ai)
            {
                toHuman.Add(rows[index].Seat);
            }
        }

        return new LoadHandover([.. toAi], [.. toHuman], host);
    }

    /// <summary>Gives the default choices of the rows.</summary>
    /// <remarks>
    /// <para>Purpose: <c>host=on</c> with <c>load=</c> skips the dialog and uses the file as it was, with the launch options' hand-overs.</para>
    /// <para>When to use: When the dialog opens, and when no dialog is shown.</para>
    /// <para>Expected outcome: Each row's default choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    public static ImmutableArray<LoadSeatChoice> Defaults(ImmutableArray<LoadDialogRow> rows) => [.. rows.Select(row => row.Default)];

    /// <summary>Words a seat for its row, after its colored number badge.</summary>
    private static string SeatName(MatchFileSeat seat, string? nickname)
    {
        bool human = seat.Kind == SeatKind.Human;
        if (nickname is null)
        {
            return human ? "Human seat" : "AI commander";
        }

        return human ? nickname : seat.WasHuman ? $"{nickname} (AI now)" : $"{nickname} (AI)";
    }
}
