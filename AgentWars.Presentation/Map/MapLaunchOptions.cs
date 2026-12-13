using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Map;

/// <summary>The options that choose what the map screen shows at start.</summary>
/// <remarks>
/// <para>Purpose: Parses the arguments after <c>--</c> on the command line: <c>map=</c>, <c>relief=off|default|high</c>, <c>view=wide|middle|close</c>, <c>look=&lt;cell&gt;</c>, <c>select=&lt;cell&gt;</c>, <c>battle=&lt;cell&gt;</c>, <c>turn=&lt;degrees&gt;</c> and <c>screenshot=&lt;file&gt;</c>. A bad or unknown option is reported in <see cref="Problems"/> and its default is used, so a typo never stops the program.</para>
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

    /// <summary>The view name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>wide</c>, <c>middle</c> or <c>close</c>.</para>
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
        foreach (string argument in arguments)
        {
            int equals = argument.IndexOf('=', StringComparison.Ordinal);
            if (equals <= 0)
            {
                problems.Add($"Unknown option '{argument}'. Use name=value.");
                continue;
            }

            string name = argument[..equals].ToLowerInvariant();
            string value = argument[(equals + 1)..];
            options = Apply(options, name, value, problems);
        }

        if (options.Busy is not null && options.Measure is null)
        {
            problems.Add("Bad option 'busy'. It needs measure=<file>. It is ignored.");
            options = options with { Busy = null };
        }

        return options with { Problems = problems.ToImmutable() };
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
            case "map" when value.Length > 0:
                return options with { MapId = value };
            case "relief" when value is "off" or "default" or "high":
                return options with { Relief = value };
            case "view" when value is "wide" or "middle" or "close":
                return options with { View = value };
            case "look" when value.Length > 0:
                return options with { Look = value };
            case "turn" when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double degrees) && double.IsFinite(degrees):
                return options with { Turn = degrees };
            case "select" when value.Length > 0:
                return options with { Select = value };
            case "battle" when value.Length > 0:
                return options with { Battle = value };
            case "measure" when value.Length > 0:
                return options with { Measure = value };
            case "screenshot" when value.Length > 0:
                return options with { Screenshot = value };
            case "busy" when Uri.TryCreate(value, UriKind.Absolute, out Uri? address) && address.Scheme == Uri.UriSchemeHttp && address.IsLoopback && address.UserInfo.Length == 0:
                return options with { Busy = address };
            default:
                problems.Add($"Bad option '{name}={value}'. The default is used.");
                return options;
        }
    }
}
