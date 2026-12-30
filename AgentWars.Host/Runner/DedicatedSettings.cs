using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Runner;

/// <summary>What a settings file of a dedicated host holds, already checked.</summary>
/// <remarks>
/// <para>Purpose: A dedicated host has no window to choose in, so one JSON file names the port, the map, the seats and the match options. The file is read once, every value is checked against the same parsers as the console's options, and a refusal names the place in the file and never repeats a value.</para>
/// <para>When to use: Made by <see cref="Read"/> or <see cref="Parse"/> when the program starts.</para>
/// <para>Expected outcome: A record that holds only values that the match accepts. A bad file never gets as far as a record.</para>
/// <para>Exceptions: None. The parsers throw <see cref="FormatException"/>.</para>
/// </remarks>
public sealed record DedicatedSettings
{
    /// <summary>The most bytes that a settings file may hold.</summary>
    /// <remarks>
    /// <para>Purpose: A file that is read whole must not be able to fill the memory.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: 256 KiB, far more than any real file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxBytes = 256 * 1024;

    /// <summary>The default port, as the console's host.</summary>
    private const int DefaultPort = 47800;

    /// <summary>The deepest nesting that a settings file may have.</summary>
    private const int MaxDepth = 8;

    /// <summary>The names that the file's top level takes besides the options of the console.</summary>
    private static readonly string[] OwnNames = ["port", "listen", "map", "seed", "turns", "seats", "standIn"];

    /// <summary>The names of the console's options that the file takes, without their dashes.</summary>
    private static readonly string[] ConsoleNames =
    [
        .. DiplomacyOptions.OptionNames, .. BattleOptions.OptionNames, .. HumanOptions.OptionNames, "--sight-cues", "--step-losses", "--full-detail", "--consult",
    ];

    /// <summary>The names that a match file fixes, so that a load refuses them.</summary>
    private static readonly string[] LoadRefused = ["map", "seed", "seats", .. ConsoleNames.Select(name => name[2..])];

    /// <summary>The names of a seat's settings.</summary>
    private static readonly string[] SeatNames = ["kind", "name", "home", "model", "effort", "sort", "doctrine"];

    /// <summary>The names of the stand-in's settings.</summary>
    private static readonly string[] StandInNames = ["model", "effort", "sort", "doctrine"];

    /// <summary>The port to listen on, 0 for a free one.</summary>
    public int Port { get; init; } = DefaultPort;

    /// <summary>Whether to listen on this computer only or on every network.</summary>
    public AgentWars.Host.Transports.ListenScope Listen { get; init; } = AgentWars.Host.Transports.ListenScope.ThisComputer;

    /// <summary>The map of a new match.</summary>
    public string MapId { get; init; } = MapCatalog.GlobalId;

    /// <summary>The seed of a new match.</summary>
    public uint Seed { get; init; } = 1;

    /// <summary>The last turn to play, or <see cref="int.MaxValue"/> for no limit.</summary>
    public int Turns { get; init; } = int.MaxValue;

    /// <summary>The seats of a new match, empty for a loaded match.</summary>
    public ImmutableArray<DedicatedSeat> Seats { get; init; } = [];

    /// <summary>The stand-in's set-up, without a key.</summary>
    public StandInOptions StandIn { get; init; } = StandInOptions.None;

    /// <summary>The messages, agreements and the AI's use of them.</summary>
    public DiplomacySettings Diplomacy { get; init; } = DiplomacySettings.Default;

    /// <summary>The battle options.</summary>
    public BattleSettings Battles { get; init; } = BattleSettings.Off;

    /// <summary>Whether the file names the battles with humans, so that the lobby keeps the value and does not follow the seats.</summary>
    public bool BattlesPicked { get; init; }

    /// <summary>The options for several humans.</summary>
    public HumanSettings Humans { get; init; } = HumanSettings.Default;

    /// <summary>Whether the sight cue lines go to observers.</summary>
    public bool SightCues { get; init; } = true;

    /// <summary>Whether units take more than one hit to destroy.</summary>
    public bool StepLosses { get; init; } = true;

    /// <summary>Whether the match file keeps every prompt, reply and draw.</summary>
    public bool FullDetail { get; init; }

    /// <summary>How the AI commanders are consulted.</summary>
    public AgentWars.Core.Consultations.ConsultMode Consult { get; init; } = AgentWars.Core.Consultations.ConsultMode.Events;

    /// <summary>Reads and checks a settings file.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a file that is too large before it reads it.</para>
    /// <para>When to use: At startup, with the path of <c>--settings</c>.</para>
    /// <para>Expected outcome: The checked settings. A refusal never holds the path of the file.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a file that cannot be read or is not valid.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    /// <param name="loaded">Whether the match file of <c>--load</c> fixes the map, the seats and the options.</param>
    /// <param name="environment">Reads an environment variable.</param>
    public static DedicatedSettings Read(string path, bool loaded, Func<string, string?> environment)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string text;
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists)
            {
                throw new FormatException("The settings file does not exist.");
            }

            if (info.Length > MaxBytes)
            {
                throw new FormatException("The settings file is larger than 256 KiB.");
            }

            text = File.ReadAllText(path, System.Text.Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The text of these exceptions holds the path, so only the sentence leaves.
            throw new FormatException("The settings file cannot be read.");
        }

        return Parse(text, loaded, environment);
    }

    /// <summary>Checks the text of a settings file.</summary>
    /// <remarks>
    /// <para>Purpose: Every refusal names the place in the file, such as <c>seats[2].home</c>, and says what is wrong, and no refusal repeats a value, so that a secret that was put in the file by mistake is not printed.</para>
    /// <para>When to use: By <see cref="Read"/>, and by tests.</para>
    /// <para>Expected outcome: The checked settings.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for text that is not valid.</para>
    /// </remarks>
    /// <param name="text">The text of the file.</param>
    /// <param name="loaded">Whether a match file fixes the map, the seats and the options.</param>
    /// <param name="environment">Reads an environment variable.</param>
    public static DedicatedSettings Parse(string text, bool loaded, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(environment);
        GameLog.Debug("Reading a settings file of {0} characters", text.Length);
        using JsonDocument document = Open(text);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("The settings file must hold one JSON object.");
        }

        RefuseSecrets(root, string.Empty);
        Dictionary<string, JsonElement> top = Members(root, string.Empty, [.. OwnNames, .. ConsoleNames.Select(name => name[2..])]);
        if (loaded)
        {
            foreach (string name in LoadRefused.Where(top.ContainsKey))
            {
                throw new FormatException($"{name} cannot be set with --load, because the match file already holds it.");
            }
        }

        Dictionary<string, string> values = new(StringComparer.Ordinal);
        foreach (string name in ConsoleNames.Select(name => name[2..]).Where(top.ContainsKey))
        {
            values["--" + name] = Scalar(top[name], name);
        }

        ImmutableArray<DedicatedSeat> seats = loaded ? [] : ReadSeats(top, environment);
        return Build(top, values, seats, environment);
    }

    /// <summary>Checks the seats' homes against the map the match will be played on.</summary>
    /// <remarks>
    /// <para>Purpose: A home that the map does not have, or one that two seats name, is found at startup and not when the match is built.</para>
    /// <para>When to use: At startup, once the map's summary has been read.</para>
    /// <para>Expected outcome: Nothing for a file whose homes exist and differ.</para>
    /// <para>Exceptions: <see cref="FormatException"/> naming the seat.</para>
    /// </remarks>
    /// <param name="map">The summary of the map.</param>
    public void CheckAgainst(MapSummary map)
    {
        ArgumentNullException.ThrowIfNull(map);
        HashSet<string> used = new(StringComparer.Ordinal);
        for (int index = 0; index < Seats.Length; index++)
        {
            if (Seats[index].Home is not { } home)
            {
                continue;
            }

            if (!map.Homes.Any(known => string.Equals(known.Id, home, StringComparison.Ordinal)))
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"seats[{index}].home is not a home region of the map {map.Id}."));
            }

            if (!used.Add(home))
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"seats[{index}].home is taken by another seat."));
            }
        }
    }

    /// <summary>Opens the JSON, with limits.</summary>
    private static JsonDocument Open(string text)
    {
        try
        {
            return JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = MaxDepth, CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false });
        }
        catch (JsonException exception)
        {
            // The text of a JSON exception can quote the input, so only the line is given.
            throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"The settings file is not valid JSON, near line {(exception.LineNumber ?? 0) + 1}."));
        }
    }

    /// <summary>Refuses a name that looks like a secret, anywhere in the file.</summary>
    private static void RefuseSecrets(JsonElement element, string place)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            int index = 0;
            foreach (JsonElement item in element.EnumerateArray())
            {
                RefuseSecrets(item, string.Create(CultureInfo.InvariantCulture, $"{place}[{index++}]"));
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (JsonProperty property in element.EnumerateObject())
        {
            string name = property.Name;
            string here = place.Length == 0 ? name : place + "." + name;
            string? variable = SecretVariable(name, place);
            if (variable is not null)
            {
                throw new FormatException($"{here} looks like a secret, and a settings file never holds one. {variable}");
            }

            RefuseSecrets(property.Value, here);
        }
    }

    /// <summary>Says where a secret belongs, or null when the name is no secret.</summary>
    private static string? SecretVariable(string name, string place)
    {
        if (name.Contains("password", StringComparison.OrdinalIgnoreCase))
        {
            return $"Put the password in the environment variable {NetworkOptions.PasswordVariable}.";
        }

        if (name.Contains("token", StringComparison.OrdinalIgnoreCase))
        {
            return "The program makes its own tokens, and no setting takes one.";
        }

        if (name.Contains("key", StringComparison.OrdinalIgnoreCase) || name.Contains("secret", StringComparison.OrdinalIgnoreCase))
        {
            return place.StartsWith("standIn", StringComparison.Ordinal)
                ? $"Put the key in the environment variable {StandInOptions.KeyVariable}."
                : $"Put the key in the environment variable {RunnerOptions.KeyVariable}.";
        }

        return null;
    }

    /// <summary>Lists the members of an object, refusing an unknown name and a name given twice.</summary>
    private static Dictionary<string, JsonElement> Members(JsonElement element, string place, IEnumerable<string> allowed)
    {
        string[] names = [.. allowed];
        Dictionary<string, JsonElement> members = new(StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            string here = place.Length == 0 ? property.Name : place + "." + property.Name;
            if (!names.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new FormatException($"{here} is not a setting.");
            }

            if (!members.TryAdd(property.Name, property.Value))
            {
                throw new FormatException($"{here} is given more than once.");
            }
        }

        return members;
    }

    /// <summary>Turns a JSON scalar into the text that the console's parsers read.</summary>
    private static string Scalar(JsonElement element, string place) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? string.Empty,
        JsonValueKind.Number => element.GetRawText(),
        JsonValueKind.True => "on",
        JsonValueKind.False => "off",
        _ => throw new FormatException($"{place} must be text, a number, true or false."),
    };

    /// <summary>Runs one of the console's parsers and names the setting in its refusal.</summary>
    private static T Checked<T>(string place, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (FormatException exception)
        {
            string sentence = exception.Message.Replace("--", string.Empty, StringComparison.Ordinal);
            throw new FormatException(sentence.Contains(place, StringComparison.Ordinal) ? sentence : $"{place}: {sentence}");
        }
    }

    /// <summary>Reads the seats of a new match.</summary>
    private static ImmutableArray<DedicatedSeat> ReadSeats(Dictionary<string, JsonElement> top, Func<string, string?> environment)
    {
        if (!top.TryGetValue("seats", out JsonElement list) || list.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("seats must be a list of two to six seats.");
        }

        List<DedicatedSeat> seats = [];
        foreach (JsonElement item in list.EnumerateArray())
        {
            string place = string.Create(CultureInfo.InvariantCulture, $"seats[{seats.Count}]");
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException($"{place} must be an object.");
            }

            seats.Add(ReadSeat(Members(item, place, SeatNames), place));
        }

        if (seats.Count is < SeatList.MinSeats or > SeatList.MaxSeats)
        {
            throw new FormatException($"seats must hold {SeatList.MinSeats} to {SeatList.MaxSeats} seats.");
        }

        if (!seats.Any(seat => seat.Kind == SeatKind.Human))
        {
            throw new FormatException("seats holds no human seat, so nobody could start the match. A match of AI sides runs with the local mode.");
        }

        ApiKey? key = null;
        if (seats.Any(seat => seat.Commander.Model is not null))
        {
            key = RunnerOptions.TryReadKey(environment, out string? problem)
                ?? throw new FormatException(problem == RunnerOptions.NoKey
                    ? $"A seat names a model, so the environment variable {RunnerOptions.KeyVariable} must hold an OpenRouter key."
                    : $"The environment variable {RunnerOptions.KeyVariable} does not hold a usable key.");
        }

        return [.. seats.Select(seat => seat with { Key = seat.Commander.Model is null ? null : key })];
    }

    /// <summary>Reads one seat.</summary>
    private static DedicatedSeat ReadSeat(Dictionary<string, JsonElement> members, string place)
    {
        string kindText = members.TryGetValue("kind", out JsonElement kind) ? Scalar(kind, place + ".kind") : throw new FormatException($"{place}.kind is missing.");
        SeatKind seatKind = kindText switch
        {
            "human" => SeatKind.Human,
            "ai" => SeatKind.Ai,
            _ => throw new FormatException($"{place}.kind must be human or ai."),
        };
        string? Text(string name) => members.TryGetValue(name, out JsonElement element) ? Scalar(element, $"{place}.{name}") : null;
        string? name = Text("name");
        if (name is not null && (name.Length == 0 || name.Length > 64 || name.Any(char.IsControl)))
        {
            throw new FormatException($"{place}.name must be 1 to 64 characters with no control character.");
        }

        string? home = Text("home");
        if (home is not null && (home.Length == 0 || home.Length > 64))
        {
            throw new FormatException($"{place}.home must be the ID of a home region.");
        }

        string? model = Text("model");
        string? effort = Text("effort");
        string? sort = Text("sort");
        string? doctrine = Text("doctrine");
        if (seatKind == SeatKind.Human && (model ?? effort ?? sort ?? doctrine) is not null)
        {
            throw new FormatException($"{place} is a human seat, so it takes no model, effort, sort or doctrine.");
        }

        return new DedicatedSeat(seatKind, name, home, ModelOf(model, effort, sort, doctrine, place));
    }

    /// <summary>Checks a seat's commander values with the console's parsers, one at a time, so that a refusal names the right value.</summary>
    private static DedicatedCommander ModelOf(string? model, string? effort, string? sort, string? doctrine, string place)
    {
        string? One(string option, string? value, string setting)
        {
            if (value is null)
            {
                return null;
            }

            try
            {
                _ = ModelOptions.Parse(new Dictionary<string, string> { [option] = value }, 1);
                return value;
            }
            catch (FormatException exception)
            {
                throw new FormatException($"{place}.{setting} is not valid: {exception.Message.Replace("--", string.Empty, StringComparison.Ordinal)}");
            }
        }

        ModelOptions read = ModelOptions.Parse(
            new Dictionary<string, string>
            {
                ["--ai-models"] = One("--ai-models", model, "model") ?? ModelOptions.ScriptedName,
                ["--ai-efforts"] = One("--ai-efforts", effort, "effort") ?? "default",
                ["--ai-sorts"] = One("--ai-sorts", sort, "sort") ?? "throughput",
                ["--ai-doctrines"] = One("--ai-doctrines", doctrine, "doctrine") ?? "random",
            },
            1);
        return new DedicatedCommander(read.Models[0], read.Efforts[0], read.Sorts[0], read.Doctrines[0] ?? DoctrineChoice.Random);
    }

    /// <summary>Puts the pieces together.</summary>
    private static DedicatedSettings Build(Dictionary<string, JsonElement> top, Dictionary<string, string> values, ImmutableArray<DedicatedSeat> seats, Func<string, string?> environment)
    {
        string Text(string name) => Scalar(top[name], name);
        int port = top.ContainsKey("port") ? (int)ReadNumber("port", Text("port"), 0, 65535) : DefaultPort;
        Dictionary<string, string> network = top.ContainsKey("listen") ? new() { ["--listen"] = Text("listen") } : [];
        NetworkOptions net = Checked("listen", () => NetworkOptions.Parse(network, RunnerMode.Host, port, environment));
        string mapId = top.ContainsKey("map") ? (MapCatalog.Exists(Text("map")) ? Text("map") : throw new FormatException($"map must be one of: {string.Join(", ", MapCatalog.Ids)}.")) : MapCatalog.GlobalId;
        StandInOptions standIn = top.TryGetValue("standIn", out JsonElement standInElement) ? ReadStandIn(standInElement, environment) : StandInOptions.None;
        BattleSettings battles = Checked("battles", () => BattleOptions.Parse(values) with { HumanBeatLimit = HumanOptions.ParseBeatLimit(values) });
        return new DedicatedSettings
        {
            Port = port,
            Listen = net.Listen,
            MapId = mapId,
            Seed = top.ContainsKey("seed") ? (uint)ReadNumber("seed", Text("seed"), 0, uint.MaxValue) : 1,
            Turns = top.ContainsKey("turns") ? (int)ReadNumber("turns", Text("turns"), 1, int.MaxValue) : int.MaxValue,
            Seats = seats,
            StandIn = standIn,
            Diplomacy = Checked("agreements", () => DiplomacyOptions.Parse(values)),
            Battles = battles,
            BattlesPicked = values.ContainsKey("--battles"),
            Humans = Checked("turn-timer", () => HumanOptions.Parse(values)),
            SightCues = Checked("sight-cues", () => SwitchOption.Parse(values, "--sight-cues", true)),
            StepLosses = Checked("step-losses", () => SwitchOption.Parse(values, "--step-losses", true)),
            FullDetail = Checked("full-detail", () => SwitchOption.Parse(values, "--full-detail", false)),
            Consult = Checked("consult", () => ModelOptions.Parse(values, 0).Consult),
        };
    }

    /// <summary>Reads the stand-in's object with the console's parser.</summary>
    private static StandInOptions ReadStandIn(JsonElement element, Func<string, string?> environment)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("standIn must be an object.");
        }

        Dictionary<string, JsonElement> members = Members(element, "standIn", StandInNames);
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        foreach ((string name, JsonElement value) in members)
        {
            values["--stand-in-" + name] = Scalar(value, "standIn." + name);
        }

        StandInOptions options = Checked("standIn", () => StandInOptions.Parse(values));
        if (options.UsesModel)
        {
            // Reading the key here proves that it is set, and the key itself is read again when the match is built.
            _ = Checked("standIn", () => StandInOptions.ReadKey(environment));
        }

        return options;
    }

    /// <summary>Reads a whole number in a range.</summary>
    private static long ReadNumber(string place, string text, long minimum, long maximum) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) && value >= minimum && value <= maximum
            ? value
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{place} must be a whole number from {minimum} to {maximum}."));
}
