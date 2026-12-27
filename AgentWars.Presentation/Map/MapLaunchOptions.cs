using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Map;

/// <summary>The options that choose what the map screen shows at start.</summary>
/// <remarks>
/// <para>Purpose: Parses the arguments after <c>--</c> on the command line: <c>map=</c>, <c>relief=off|default|high</c>, <c>view=wide|middle|close|closest</c>, <c>look=&lt;cell&gt;</c>, <c>select=&lt;cell&gt;</c>, <c>battle=&lt;cell&gt;</c>, <c>turn=&lt;degrees&gt;</c>, <c>screenshot=&lt;file&gt;</c>, <c>recording=&lt;file&gt;</c> and <c>recording-turn=&lt;number&gt;</c> and <c>palette=&lt;name&gt;</c> and <c>panel=&lt;name&gt;</c> and <c>effects-off=&lt;names&gt;</c>, a comma-separated list of the effects to leave out for measuring (see <see cref="LookEffect"/>). A bad or unknown option is reported in <see cref="Problems"/> and its default is used, so a typo never stops the program.</para>
/// <para>When to use: Once at start, with the arguments that follow <c>--</c>.</para>
/// <para>Expected outcome: An immutable record. The defaults are the global map, Miller, Default relief and the wide view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MapLaunchOptions
{
    /// <summary>The map to show.</summary>
    /// <remarks>
    /// <para>Purpose: The ID of a map, such as <c>global</c> or <c>western_europe</c>.</para>
    /// <para>When to use: When loading.</para>
    /// <para>Expected outcome: <c>global</c> unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string MapId { get; init; } = "global";

    /// <summary>The relief setting name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>off</c>, <c>default</c> or <c>high</c>.</para>
    /// <para>When to use: When choosing the exaggeration.</para>
    /// <para>Expected outcome: <c>default</c> unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Relief { get; init; } = "default";

    /// <summary>Whether the relief option was given.</summary>
    /// <remarks>
    /// <para>Purpose: A given relief wins over the saved choice and is not saved.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: True only when <c>relief=</c> was on the command line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReliefGiven { get; init; }

    /// <summary>The view name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>wide</c>, <c>middle</c>, <c>close</c> or <c>closest</c>.</para>
    /// <para>When to use: When placing the camera.</para>
    /// <para>Expected outcome: <c>wide</c> unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string View { get; init; } = "wide";

    /// <summary>The hex to look at, as H3 text, or null for the middle of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Aims the camera.</para>
    /// <para>When to use: When placing the camera.</para>
    /// <para>Expected outcome: Null unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Look { get; init; }

    /// <summary>The camera's rotation in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the camera turned.</para>
    /// <para>When to use: When placing the camera.</para>
    /// <para>Expected outcome: 0 unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Turn { get; init; }

    /// <summary>The hex to select at start, as H3 text, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Selects a hex as a click would, so a screenshot can show it.</para>
    /// <para>When to use: After the map loads.</para>
    /// <para>Expected outcome: Null unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Select { get; init; }

    /// <summary>The hex to open a battle on at start, as H3 text, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a battle as the panel's button would, so a screenshot can show it.</para>
    /// <para>When to use: After the map loads.</para>
    /// <para>Expected outcome: Null unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Battle { get; init; }

    /// <summary>The file to write a frame time measurement to, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the measurement of the three views, which writes its result there and quits.</para>
    /// <para>When to use: After the map and any battle are loaded.</para>
    /// <para>Expected outcome: Null unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Measure { get; init; }

    /// <summary>The file to save a picture to, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a screenshot once the map is drawn, and then quits.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: Null unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Screenshot { get; init; }

    /// <summary>The address of a model server on this machine to load during a measurement, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a measurement run model calls and saves beside the camera, to show whether they slow a frame. Only an absolute http address on a loopback host is accepted, so this option can never send anything to another machine.</para>
    /// <para>When to use: By the measurement, with <see cref="Measure"/>.</para>
    /// <para>Expected outcome: Null unless given, valid, and given together with <see cref="Measure"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Uri? Busy { get; init; }

    /// <summary>The address of a model server on this machine that the commanders call, or null for the real service.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look at a match led by models without a real key. Only an absolute http address on a loopback host is accepted, so this option can never send a key to another machine.</para>
    /// <para>When to use: By the client, for the model list and the led seats.</para>
    /// <para>Expected outcome: Null unless given and valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Uri? Models { get; init; }

    /// <summary>The map of a match to start at once.</summary>
    /// <remarks>
    /// <para>Purpose: <c>match=</c> skips the new-game screen and starts a match on this map with the first free homes.</para>
    /// <para>When to use: By the client's start-up code.</para>
    /// <para>Expected outcome: A map ID, or null when the program opens on the new-game screen or the map proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Match { get; init; }

    /// <summary>The number of sides of a started match.</summary>
    /// <remarks>
    /// <para>Purpose: <c>sides=</c> from 2 to 6. Whether the map takes that many is checked when the map's summary is known.</para>
    /// <para>When to use: With <see cref="Match"/>, and as the start value of the new-game screen.</para>
    /// <para>Expected outcome: 2 when the option is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Sides { get; init; } = 2;

    /// <summary>Whether the match is started as Observe only.</summary>
    /// <remarks>
    /// <para>Purpose: <c>observe=on</c> gives every side to a scripted commander and puts the player in the observer's chair.</para>
    /// <para>When to use: With <see cref="Match"/>, and as the start value of the new-game screen.</para>
    /// <para>Expected outcome: False when the option is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Observe { get; init; }

    /// <summary>The seed of a started match.</summary>
    /// <remarks>
    /// <para>Purpose: <c>seed=</c> makes a match repeatable.</para>
    /// <para>When to use: When the match is created.</para>
    /// <para>Expected outcome: A number, or null to draw a fresh one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public uint? Seed { get; init; }

    /// <summary>The folder where a started match writes its file.</summary>
    /// <remarks>
    /// <para>Purpose: <c>matches=</c> keeps tests and checks out of the default folder.</para>
    /// <para>When to use: When the match is created.</para>
    /// <para>Expected outcome: A folder, or null for the default one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Matches { get; init; }

    /// <summary>Whether the match file keeps every prompt, reply and random draw for this run.</summary>
    /// <remarks>
    /// <para>Purpose: <c>full-detail=on|off</c>. It has no Settings row and is not stored.</para>
    /// <para>When to use: Read when a match starts or a saved match loads.</para>
    /// <para>Expected outcome: False by default. When on, the file grows much larger and holds everything that every commander was told.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FullDetail { get; init; }

    /// <summary>The saved match to open at once.</summary>
    /// <remarks>
    /// <para>Purpose: <c>load=</c> loads a match file and skips the new-game screen. <c>recording=</c> wins over it, and the options that start a new match are a problem beside it and are ignored.</para>
    /// <para>When to use: By the client's start-up code.</para>
    /// <para>Expected outcome: A file name, or null. The name is never put in a problem text, because a folder name can hold a person's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Load { get; init; }

    /// <summary>The seats of a saved match that go to an AI commander, as numbers.</summary>
    /// <remarks>
    /// <para>Purpose: <c>ai-seats=</c> means the same as the console's option: a human seat that the player no longer plays.</para>
    /// <para>When to use: With <see cref="Load"/>. The client plays one active human seat, so a file with another one needs this.</para>
    /// <para>Expected outcome: Seat numbers from 1 to 6 with no repeat, or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> AiSeats { get; init; } = [];

    /// <summary>The seats of a saved match that go back to a person, as numbers.</summary>
    /// <remarks>
    /// <para>Purpose: <c>human-seats=</c> means the same as the console's option: an AI seat that a person played before.</para>
    /// <para>When to use: With <see cref="Load"/>.</para>
    /// <para>Expected outcome: Seat numbers from 1 to 6 with no repeat, or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> HumanSeats { get; init; } = [];

    /// <summary>The recording to open at once.</summary>
    /// <remarks>
    /// <para>Purpose: <c>recording=</c> opens an Electron recording and skips the new-game screen. A match option given with it is a problem and is ignored.</para>
    /// <para>When to use: By the client's start-up code.</para>
    /// <para>Expected outcome: A file name, or null. The name is never put in a problem text, because a folder name can hold a person's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Recording { get; init; }

    /// <summary>The AI-only battle options, which only <c>match=</c> uses.</summary>
    /// <remarks>
    /// <para>Purpose: Holds <c>ai-only-battles</c> and <c>beat-limit</c>.</para>
    /// <para>When to use: By the client when it starts the match of <c>match=</c>.</para>
    /// <para>Expected outcome: Battles are off unless the options turned them on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleLaunchOptions Battles { get; init; } = new();

    /// <summary>The options that join a match on another computer.</summary>
    /// <remarks>
    /// <para>Purpose: Holds <c>join=</c> and <c>player=</c>, which <see cref="NetworkLaunchOptions"/> reads.</para>
    /// <para>When to use: By the client when it starts.</para>
    /// <para>Expected outcome: No join unless the options asked for one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkLaunchOptions Network { get; init; } = new();

    /// <summary>The turn that a recording opens on.</summary>
    /// <remarks>
    /// <para>Purpose: <c>recording-turn=</c> names a recorded turn. One that the recording lacks is reported when the file is open, and the last turn is used.</para>
    /// <para>When to use: With <see cref="Recording"/>.</para>
    /// <para>Expected outcome: A whole number of 1 or more, or null for the last turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? RecordingTurn { get; init; }

    /// <summary>Whether an option of the map proof was given.</summary>
    /// <remarks>
    /// <para>Purpose: <c>map=</c>, <c>select=</c>, <c>battle=</c>, <c>busy=</c> and the older display options open the map proof, as before. <c>screenshot=</c> alone does too, but <c>screenshot=</c> with <c>sides=</c> or <c>observe=</c> and no other proof option saves the new-game screen.</para>
    /// <para>When to use: Through <see cref="OpensMapProof"/>.</para>
    /// <para>Expected outcome: True when any of them was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ProofRequested { get; init; }

    /// <summary>Whether the new-game screen is asked for by name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>screenshot=</c> with <c>sides=</c> or <c>observe=</c> and no map option saves the new-game screen, as tools use it, and every other start without a match or a recording opens on the title screen.</para>
    /// <para>When to use: At the start of the client.</para>
    /// <para>Expected outcome: True only for those forms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NewGameScreenRequested { get; init; }

    /// <summary>Tells whether the program shows the map proof.</summary>
    /// <remarks>
    /// <para>Purpose: With no options, or only the match options, the program opens on the new-game screen instead.</para>
    /// <para>When to use: By <c>Main</c>.</para>
    /// <para>Expected outcome: True when a proof option was given and neither a match nor a recording was asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OpensMapProof => ProofRequested && Match is null && Recording is null && Load is null && Network.Join is null && !Network.Host;

    /// <summary>The effects that <c>effects-off=</c> switched off.</summary>
    /// <remarks>
    /// <para>Purpose: Measures each effect against the same build. The option goes with every other option and never changes which screen opens.</para>
    /// <para>When to use: Read once by the client's look switches.</para>
    /// <para>Expected outcome: Empty by default, and with an empty value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<LookEffect> EffectsOff { get; init; } = [];

    /// <summary>The map palette that <c>palette=</c> named.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the map with another palette, so that whole palettes can be compared in pictures. It beats the Map palette setting for this run. Like <c>effects-off=</c> it goes with every other option and never changes which screen opens.</para>
    /// <para>When to use: Read when the client starts, before anything is drawn.</para>
    /// <para>Expected outcome: The default palette, and after an unknown name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapPalette Palette { get; init; } = MapPalettes.Default;

    /// <summary>The dialog that <c>panel=</c> asked to open for a picture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <c>screenshot=</c> take a picture of one named dialog, so that the layout of each can be proved. It is only a picture tool and needs <c>screenshot=</c>.</para>
    /// <para>When to use: By the client's screenshot, after the screen it opens from is shown.</para>
    /// <para>Expected outcome: <see cref="LaunchPanel.None"/> after an unknown name or an option that does not go with it. See <see cref="LaunchPanels"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LaunchPanel Panel { get; init; }

    /// <summary>The documentation shot that <c>docshot=</c> asked the client to stage for a picture.</summary>
    /// <remarks>
    /// <para>Purpose: A picture tool for the README and the how-to-play guide, like <see cref="Panel"/>.</para>
    /// <para>When to use: By the client when it takes a screenshot.</para>
    /// <para>Expected outcome: <see cref="Map.DocShot.None"/> after an unknown name or an option that does not go with it. See <see cref="DocShots"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DocShot DocShot { get; init; }

    /// <summary>The file that <c>buildtime=</c> writes the times of a build edit of many hexes to.</summary>
    /// <remarks>
    /// <para>Purpose: A measuring tool. It needs <c>load=</c> and a window. See <see cref="BuildTimeLaunch"/>.</para>
    /// <para>When to use: By the client once the loaded match is drawn.</para>
    /// <para>Expected outcome: A file name, or null when not given or refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? BuildTime { get; init; }

    /// <summary>The sample weather of <c>weather=</c>, which the map proof paints, or null.</summary>
    public ProofWeather? Weather { get; init; }

    /// <summary>Whether <c>palette=</c> named the palette.</summary>
    /// <remarks>
    /// <para>Purpose: A palette that the launch gave wins over the Map palette setting for this run, as a given relief does.</para>
    /// <para>When to use: By the client when it applies the setting.</para>
    /// <para>Expected outcome: True only for a known palette name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PaletteGiven { get; init; }

    /// <summary>The messages about bad options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the caller log each as an error.</para>
    /// <para>When to use: After parsing.</para>
    /// <para>Expected outcome: Empty when every option was good.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> Problems { get; init; } = [];

    /// <summary>Parses the arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each <c>name=value</c>, ignores arguments without an equals sign that start with a dash (the engine's own), and notes the rest as problems.</para>
    /// <para>When to use: At start.</para>
    /// <para>Expected outcome: The options, with defaults where an option is missing or bad.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments after <c>--</c>.</param>
    public static MapLaunchOptions Parse(IEnumerable<string> arguments)
    {
        var options = new MapLaunchOptions();
        ImmutableArray<string>.Builder problems = ImmutableArray.CreateBuilder<string>();
        HashSet<string> given = [];
        (NetworkLaunchOptions network, List<string> remaining) = NetworkLaunchOptions.Take(arguments, problems);
        options = options with { Network = network };
        (options, List<string> list) = BattleLaunchOptions.Take(options, remaining, problems);
        bool hasRecording = list.Any(argument => argument.StartsWith("recording=", StringComparison.OrdinalIgnoreCase) || argument.StartsWith("load=", StringComparison.OrdinalIgnoreCase));
        foreach (string argument in list)
        {
            int equals = argument.IndexOf('=', StringComparison.Ordinal);
            if (equals <= 0)
            {
                // A path with a space and no quotes arrives as several arguments, so with a recording the rest of it is never quoted.
                problems.Add(hasRecording ? "Unknown option. Use name=value, and put a path with spaces in quotes." : $"Unknown option '{argument}'. Use name=value.");
                continue;
            }

            string name = argument[..equals].ToLowerInvariant();
            string value = argument[(equals + 1)..];
            given.Add(name);
            options = Apply(options, name, value, problems);
        }

        if (options.Recording is not null)
        {
            foreach (string clash in Clashes(given, RecordingClashes))
            {
                problems.Add($"Bad option '{clash}'. It cannot be used with recording=. The recording is opened and it is ignored.");
            }

            options = options with { Match = null, Select = null, Battle = null, Busy = null, Weather = null, Load = null, AiSeats = [], HumanSeats = [] };
        }
        else if (options.Load is not null)
        {
            foreach (string clash in Clashes(given, LoadClashes))
            {
                problems.Add($"Bad option '{clash}'. It cannot be used with load=. The saved match is loaded and it is ignored.");
            }

            options = options with { Match = null, Select = null, Battle = null, Busy = null, Weather = null, Sides = 2, Observe = false, Seed = null, MapId = "global", ProofRequested = options.ProofRequested && !given.Overlaps(["map", "select", "battle", "busy", "weather"]) };
        }
        else if (options.Match is not null)
        {
            foreach (string clash in Clashes(given, MatchClashes))
            {
                problems.Add($"Bad option '{clash}'. It cannot be used with match=. The match is started and it is ignored.");
            }

            options = options with { Weather = null };
        }

        foreach (string seats in SeatListOptions.Where(name => given.Contains(name) && options.Load is null && options.Recording is null))
        {
            problems.Add($"Bad option '{seats}'. It needs load=<file>. It is ignored.");
        }

        if (options.RecordingTurn is not null && options.Recording is null)
        {
            problems.Add("Bad option 'recording-turn'. It needs recording=<file>. It is ignored.");
            options = options with { RecordingTurn = null };
        }

        if (options.Match is null && given.Contains("screenshot") && (given.Contains("sides") || given.Contains("observe")) && !given.Overlaps(ProofOnly))
        {
            options = options with { ProofRequested = false, NewGameScreenRequested = true };
        }

        if (options.Busy is not null && options.Measure is null)
        {
            problems.Add("Bad option 'busy'. It needs measure=<file>. It is ignored.");
            options = options with { Busy = null };
        }

        (options, string? panelProblem) = LaunchPanels.Check(options, given);
        (options, string? shotProblem) = DocShots.Check(options, given);
        (options, string? buildTimeProblem) = BuildTimeLaunch.Check(options, given);
        problems.AddRange(new[] { panelProblem, shotProblem, buildTimeProblem }.OfType<string>());

        return options with { Problems = problems.ToImmutable() };
    }

    /// <summary>The options that always mean the map proof, whatever else is given.</summary>
    private static readonly string[] ProofOnly = ["map", "relief", "view", "look", "turn", "select", "battle", "measure", "busy", "weather"];

    /// <summary>The options that cannot be given with <c>match=</c>.</summary>
    private static readonly string[] MatchClashes = ["map", "select", "battle", "busy", "weather"];

    /// <summary>The options that cannot be given with <c>recording=</c>.</summary>
    private static readonly string[] RecordingClashes = ["match", "map", "select", "battle", "busy", "weather", "sides", "observe", "seed", "matches", "full-detail", "load", "ai-seats", "human-seats"];

    /// <summary>The options that only mean something with <c>load=</c>.</summary>
    private static readonly string[] SeatListOptions = ["ai-seats", "human-seats"];

    /// <summary>The options that a saved match already decides, or that open something else.</summary>
    private static readonly string[] LoadClashes = ["match", "map", "select", "battle", "busy", "weather", "sides", "observe", "seed"];

    /// <summary>Lists the given options that clash with a mode.</summary>
    /// <remarks>
    /// <para>Purpose: <c>map=</c>, <c>select=</c>, <c>battle=</c> and <c>busy=</c> belong to the map proof, and a recording takes no match option either.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The names that clash, in a fixed order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="given">The names of the options that were given.</param>
    /// <param name="clashing">The names that the mode cannot share.</param>
    private static IEnumerable<string> Clashes(HashSet<string> given, string[] clashing) =>
        clashing.Where(given.Contains);

    /// <summary>Reads a list of seat numbers.</summary>
    /// <remarks>
    /// <para>Purpose: The same lists as the console's <c>--ai-seats</c>: numbers from 1 to 6, separated by commas, with no repeat.</para>
    /// <para>When to use: For <c>ai-seats=</c> and <c>human-seats=</c>.</para>
    /// <para>Expected outcome: The numbers, or null when the text is not such a list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The text.</param>
    private static ImmutableArray<int>? ReadSeats(string value)
    {
        List<int> seats = [];
        foreach (string part in value.Split(',').Select(part => part.Trim()))
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number is < 1 or > 6 || seats.Contains(number))
            {
                return null;
            }

            seats.Add(number);
        }

        return [.. seats];
    }

    /// <summary>Reads the list of effects to switch off.</summary>
    /// <remarks>
    /// <para>Purpose: A name that is not an effect is a problem, and the known names in the list still count. An empty value switches nothing off, and a repeated name counts once.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The set of known effects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The comma-separated names.</param>
    /// <param name="problems">Receives a message for each unknown name.</param>
    private static ImmutableHashSet<LookEffect> ParseEffects(string value, ImmutableArray<string>.Builder problems)
    {
        ImmutableHashSet<LookEffect>.Builder effects = ImmutableHashSet.CreateBuilder<LookEffect>();
        foreach (string name in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            LookEffect? known = Enum.GetValues<LookEffect>().Cast<LookEffect?>().FirstOrDefault(effect => string.Equals(effect.ToString(), name, StringComparison.OrdinalIgnoreCase));
            if (known is { } effect)
            {
                effects.Add(effect);
            }
            else
            {
                problems.Add($"Bad option 'effects-off={name}'. It is not an effect. It is ignored.");
            }
        }

        return effects.ToImmutable();
    }

    /// <summary>Applies one option.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the value and keeps the old one with a problem when it is bad.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The updated options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options so far.</param>
    /// <param name="name">The lowercase option name.</param>
    /// <param name="value">The value.</param>
    /// <param name="problems">Receives a message for a bad option.</param>
    private static MapLaunchOptions Apply(MapLaunchOptions options, string name, string value, ImmutableArray<string>.Builder problems)
    {
        switch (name)
        {
            case "match" when value.Length > 0:
                return options with { Match = value };
            case "sides" when int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int sides) && sides is >= 2 and <= 6:
                return options with { Sides = sides };
            case "observe" when value is "on" or "off":
                return options with { Observe = value == "on" };
            case "seed" when uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out uint seed):
                return options with { Seed = seed };
            case "matches" when value.Length > 0:
                return options with { Matches = value };
            case "full-detail" when value is "on" or "off":
                return options with { FullDetail = value == "on" };
            case "load" when value.Length > 0:
                return options with { Load = value };
            case "ai-seats" when ReadSeats(value) is { } aiSeats:
                return options with { AiSeats = aiSeats };
            case "human-seats" when ReadSeats(value) is { } humanSeats:
                return options with { HumanSeats = humanSeats };
            case "recording" when value.Length > 0:
                return options with { Recording = value };
            case "recording-turn" when int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int recordedTurn) && recordedTurn >= 1:
                return options with { RecordingTurn = recordedTurn };
            case "map" when value.Length > 0:
                return options with { MapId = value, ProofRequested = true };
            case "relief" when value is "off" or "default" or "high":
                return options with { Relief = value, ReliefGiven = true, ProofRequested = true };
            case "weather" when ProofWeatherField.TryParse(value, out ProofWeather weather):
                return options with { Weather = weather, ProofRequested = true };
            case "view" when value is "wide" or "middle" or "close" or "closest":
                return options with { View = value, ProofRequested = true };
            case "look" when value.Length > 0:
                return options with { Look = value, ProofRequested = true };
            case "turn" when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double degrees) && double.IsFinite(degrees):
                return options with { Turn = degrees, ProofRequested = true };
            case "select" when value.Length > 0:
                return options with { Select = value, ProofRequested = true };
            case "battle" when value.Length > 0:
                return options with { Battle = value, ProofRequested = true };
            case "measure" when value.Length > 0:
                return options with { Measure = value, ProofRequested = true };
            case "screenshot" when value.Length > 0:
                return options with { Screenshot = value, ProofRequested = true };
            case "buildtime" when value.Length > 0:
                return options with { BuildTime = value };
            case "busy" when Uri.TryCreate(value, UriKind.Absolute, out Uri? address) && address.Scheme == Uri.UriSchemeHttp && address.IsLoopback && address.UserInfo.Length == 0:
                return options with { Busy = address, ProofRequested = true };
            case "effects-off":
                return options with { EffectsOff = ParseEffects(value, problems) };
            case "palette" when MapPalettes.TryFind(value, out MapPalette palette):
                return options with { Palette = palette, PaletteGiven = true };
            case "palette":
                problems.Add($"Bad option 'palette={value}'. It is not a palette. It is ignored.");
                return options;
            case "panel" when LaunchPanels.TryFind(value, out LaunchPanel panel):
                return options with { Panel = panel };
            case "panel":
                problems.Add($"Bad option 'panel={value}'. It is not a panel. It is ignored.");
                return options;
            case "docshot" when DocShots.TryFind(value, out DocShot shot):
                return options with { DocShot = shot };
            case "docshot":
                problems.Add($"Bad option 'docshot={value}'. It is not a documentation shot. It is ignored.");
                return options;
            case "models" when Uri.TryCreate(value, UriKind.Absolute, out Uri? service) && service.Scheme == Uri.UriSchemeHttp && service.IsLoopback && service.UserInfo.Length == 0:
                return options with { Models = service };
            default:
                // The value of recording= is a path, so it never enters a message.
                problems.Add(name is "recording" or "load" ? $"Bad option '{name}'. The file name is empty. It is ignored." : name is "ai-seats" or "human-seats" ? $"Bad option '{name}={value}'. Use seat numbers from 1 to 6, such as 2,3. It is ignored." : $"Bad option '{name}={value}'. The default is used.");
                return options;
        }
    }
}
