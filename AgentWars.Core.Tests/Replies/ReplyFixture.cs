using System.Text.Json;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Replies;

/// <summary>A small match for reading replies: the opening of the exported world match, as its first seat sees it.</summary>
/// <remarks>
/// <para>Purpose: Gives the reader tests real hex codes and real unit IDs.</para>
/// <para>When to use: In the tests of the reply reader.</para>
/// <para>Expected outcome: A context, two codes of cells with units, and the IDs of a land unit and a ship.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ReplyFixture
{
    /// <summary>Picks the units and hexes the tests use from the view of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Create builds the fixture through it so every test starts from the same two hexes.</para>
    /// <para>When to use: Only from Create.</para>
    /// <para>Expected outcome: A fixture that holds the view, its hex codes, one unit of the seat, a visible unit in another hex, and the codes of the two hexes.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the view has no unit of its seat or no unit in a second hex.</para>
    /// </remarks>
    /// <param name="view">The first seat's view of the opening.</param>
    private ReplyFixture(CommanderView view)
    {
        View = view;
        Codes = view.Codes;
        Own = view.Units.First(unit => unit.Owner.Seat == view.Seat);
        Other = view.Units.First(unit => unit.Cell != Own.Cell);
        CodeA = Codes.Code(Own.Cell);
        CodeB = Codes.Code(Other.Cell);
    }

    /// <summary>Gets the view the context is built from.</summary>
    public CommanderView View { get; }

    /// <summary>Gets the hex codes of the map.</summary>
    public MapCodes Codes { get; }

    /// <summary>Gets a unit of the seat.</summary>
    public MatchUnit Own { get; }

    /// <summary>Gets a visible unit in another hex.</summary>
    public MatchUnit Other { get; }

    /// <summary>Gets the code of the hex of <see cref="Own"/>.</summary>
    public string CodeA { get; }

    /// <summary>Gets the code of the hex of <see cref="Other"/>.</summary>
    public string CodeB { get; }

    /// <summary>Builds the fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the world match once for each call.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A fixture for the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ReplyFixture Create()
    {
        ExportedAiMatch match = ExportedAi.Match("world");
        (GameMap map, MatchState start) = AiStates.Start(match);
        return new ReplyFixture(CommanderView.For(map, start, start.Seats[0].Id));
    }

    /// <summary>Finds a well formed code that names no hex of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Tests the refusal of a code the map does not have.</para>
    /// <para>When to use: In a test of an unknown code.</para>
    /// <para>Expected outcome: A two-character upper case code.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when every code is used.</para>
    /// </remarks>
    public string UnusedCode() => UnusedCodeIn(Codes);

    /// <summary>Finds a well formed code that names no hex of the given map.</summary>
    /// <remarks>
    /// <para>Purpose: Tests that have only a workspace need the same unknown code.</para>
    /// <para>When to use: In a test of an unknown code.</para>
    /// <para>Expected outcome: A two-character upper case code.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when every code is used.</para>
    /// </remarks>
    /// <param name="codes">The map's codes.</param>
    public static string UnusedCodeIn(MapCodes codes) =>
        (from first in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789" from second in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789" select $"{first}{second}").First(code => !codes.IsValid(code));

    /// <summary>Opens a workspace on the fixture's match.</summary>
    /// <remarks>
    /// <para>Purpose: Tests that apply what a reply said need somewhere to apply it.</para>
    /// <para>When to use: At the start of such a test.</para>
    /// <para>Expected outcome: A new workspace for the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultWorkspace Workspace() => new(View.Map, View.State, View.Seat);

    /// <summary>Gives the memory the seat holds in a workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Reads back what was stored.</para>
    /// <para>When to use: After applying.</para>
    /// <para>Expected outcome: The seat's memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace.</param>
    public CommanderMemory MemoryIn(ConsultWorkspace workspace) => workspace.State.Seats.First(seat => seat.Id == View.Seat).Memory;

    /// <summary>Gives the context for a reply.</summary>
    /// <remarks>
    /// <para>Purpose: The reader's input.</para>
    /// <para>When to use: Before reading.</para>
    /// <para>Expected outcome: A context with these units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tactical">True for a battle.</param>
    /// <param name="production">True when production is on.</param>
    public ReplyContext Context(bool tactical = false, bool production = false) => new(Codes, View.Units, tactical, production);

    /// <summary>Reads a reply text.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the reader with this context.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: The parsed reply, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The reply.</param>
    /// <param name="tactical">True for a battle.</param>
    /// <param name="production">True when production is on.</param>
    public ParsedReply? Read(string content, bool tactical = false, bool production = false) => ReplyReader.Read(content, Context(tactical, production));

    /// <summary>Quotes text as a JSON string.</summary>
    /// <remarks>
    /// <para>Purpose: Builds reply text with IDs in it.</para>
    /// <para>When to use: In the tests.</para>
    /// <para>Expected outcome: The quoted text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static string Q(string text) => JsonSerializer.Serialize(text);
}
