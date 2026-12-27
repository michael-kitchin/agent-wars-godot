using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Map;

/// <summary>The names, rules and sample data of the <c>panel=</c> launch option.</summary>
/// <remarks>
/// <para>Purpose: <c>panel=&lt;name&gt;</c> opens a named dialog so that <c>screenshot=</c> can take its picture. It is only a picture tool: it never changes a real session, so a name that does not go with the other options is refused with a problem.</para>
/// <para>When to use: <see cref="MapLaunchOptions.Parse"/> calls <see cref="TryFind"/> and <see cref="Check"/>, and the client's opener reads the sample data.</para>
/// <para>Expected outcome: A refused option leaves <see cref="MapLaunchOptions.Panel"/> as <see cref="LaunchPanel.None"/> and adds one problem sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LaunchPanels
{
    private static readonly (string Name, LaunchPanel Panel)[] Names =
    [
        ("settings-computer", LaunchPanel.SettingsComputer),
        ("settings-about", LaunchPanel.SettingsAbout),
        ("settings-match", LaunchPanel.SettingsMatch),
        ("game-options", LaunchPanel.GameOptions),
        ("commander", LaunchPanel.Commander),
        ("lobby-options", LaunchPanel.LobbyOptions),
        ("load-seats", LaunchPanel.LoadSeats),
    ];

    private static readonly string[] ProofOptions = ["map", "relief", "view", "look", "turn", "select", "battle", "measure", "busy", "weather"];

    /// <summary>The seats that the seat dialog shows in a picture.</summary>
    /// <remarks>
    /// <para>Purpose: No file is read for a picture, so three fixed seats use the wording that real seats get, with a nickname of the full 16 characters.</para>
    /// <para>When to use: With <see cref="SampleWasHuman"/> and <see cref="SampleSubtitle"/>, for the seat dialog's solo opening.</para>
    /// <para>Expected outcome: Seat 1 Human seat, seat 2 Admiral Hartwell and seat 3 Marshal Grey (AI now).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<LoadDialogRow> SampleSeats { get; } =
    [
        new LoadDialogRow(1, "Human seat", [LoadSeatChoice.Me, LoadSeatChoice.Ai], LoadSeatChoice.Me),
        new LoadDialogRow(2, "Admiral Hartwell", [LoadSeatChoice.Me, LoadSeatChoice.Ai], LoadSeatChoice.Ai),
        new LoadDialogRow(3, "Marshal Grey (AI now)", [LoadSeatChoice.Ai, LoadSeatChoice.Me], LoadSeatChoice.Ai),
    ];

    /// <summary>Whether each sample seat was held by a human, for the wording of the choices.</summary>
    public static ImmutableArray<bool> SampleWasHuman { get; } = [true, true, true];

    /// <summary>The line under the seat dialog's heading in a picture, in the shape of <see cref="LoadHandoverModel.Subtitle"/>.</summary>
    public static string SampleSubtitle => "Turn 12 \u00b7 Western Europe";

    /// <summary>Finds a panel by its name, in any case.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the value of <c>panel=</c>.</para>
    /// <para>When to use: When the option is parsed.</para>
    /// <para>Expected outcome: True for one of the seven names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="panel">The panel, or <see cref="LaunchPanel.None"/>.</param>
    public static bool TryFind(string name, out LaunchPanel panel)
    {
        foreach ((string known, LaunchPanel candidate) in Names)
        {
            if (string.Equals(known, name, StringComparison.OrdinalIgnoreCase))
            {
                panel = candidate;
                return true;
            }
        }

        panel = LaunchPanel.None;
        return false;
    }

    /// <summary>The name of a panel as the option spells it.</summary>
    /// <remarks>
    /// <para>Purpose: For messages and logs.</para>
    /// <para>When to use: When a panel is named in a sentence.</para>
    /// <para>Expected outcome: The lowercase name, or an empty text for <see cref="LaunchPanel.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel.</param>
    public static string Name(LaunchPanel panel) => Names.FirstOrDefault(entry => entry.Panel == panel).Name ?? string.Empty;

    /// <summary>Checks a good panel name against the other options.</summary>
    /// <remarks>
    /// <para>Purpose: A panel needs <c>screenshot=</c> and the screen it opens from. Settings, Match needs <c>match=</c> or <c>load=</c>, and the lobby needs <c>host=on</c>. The five panels that open over the new-game screen show that screen with <c>screenshot=</c> alone, as <c>sides=</c> does.</para>
    /// <para>When to use: Once, at the end of parsing.</para>
    /// <para>Expected outcome: The options unchanged for a panel that fits, with the new-game screen asked for where it applies. For a panel that does not fit, <see cref="MapLaunchOptions.Panel"/> is reset and one sentence is returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options after parsing.</param>
    /// <param name="given">The lowercase names of the options that were given.</param>
    public static (MapLaunchOptions Options, string? Problem) Check(MapLaunchOptions options, IReadOnlySet<string> given)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(given);
        if (options.Panel == LaunchPanel.None)
        {
            return (options, null);
        }

        string? refusal = Refusal(options, given);
        if (refusal is not null)
        {
            return (options with { Panel = LaunchPanel.None }, $"Bad option 'panel={Name(options.Panel)}'. {refusal} It is ignored.");
        }

        bool overNewGame = options.Panel is not (LaunchPanel.SettingsMatch or LaunchPanel.LobbyOptions);
        return (overNewGame ? options with { ProofRequested = false, NewGameScreenRequested = true } : options, null);
    }

    private static string? Refusal(MapLaunchOptions options, IReadOnlySet<string> given)
    {
        bool joins = options.Network.Join is not null;
        bool hosts = options.Network.Host;
        if (!given.Contains("screenshot"))
        {
            return "It needs screenshot=<file>.";
        }

        string? clash = options.Panel switch
        {
            LaunchPanel.SettingsMatch => First(given, "recording", "measure") ?? (joins ? "join" : hosts ? "host" : null),
            LaunchPanel.LobbyOptions => First(given, "measure") ?? (joins ? "join" : null),
            _ => First(given, ["match", "load", "recording", .. ProofOptions]) ?? (joins ? "join" : hosts ? "host" : null),
        };
        if (clash is not null)
        {
            return $"It cannot be used with {clash}=.";
        }

        return options.Panel switch
        {
            LaunchPanel.SettingsMatch when !given.Contains("match") && !given.Contains("load") => "It needs match=<map> or load=<file>.",
            LaunchPanel.LobbyOptions when !hosts => "It needs host=on.",
            _ => null,
        };
    }

    private static string? First(IReadOnlySet<string> given, params string[] names) => names.FirstOrDefault(given.Contains);
}
