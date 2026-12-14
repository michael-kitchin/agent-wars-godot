using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Runner;

/// <summary>Which models lead the AI seats, from the command line.</summary>
/// <remarks>
/// <para>Purpose: Holds one entry for each AI seat, in seat order, for the model, the reasoning effort, the provider order and the doctrine, and the rule for when a model is consulted. It never holds a key: that comes only from the environment.</para>
/// <para>When to use: Made by <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> for the <c>local</c> and <c>host</c> modes.</para>
/// <para>Expected outcome: With no option, every AI seat is scripted, so no request is ever made.</para>
/// <para>Exceptions: <see cref="Parse"/> throws a format exception for a wrong number of entries or an unknown value.</para>
/// </remarks>
public sealed record ModelOptions
{
    /// <summary>The names of the options this type reads.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser accept them in the <c>local</c> and <c>host</c> modes only.</para>
    /// <para>When to use: Read by <see cref="RunnerOptions"/>.</para>
    /// <para>Expected outcome: Five option names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> OptionNames = ["--ai-models", "--ai-efforts", "--ai-sorts", "--ai-doctrines", "--consult"];

    /// <summary>The entry that names a scripted commander.</summary>
    /// <remarks>
    /// <para>Purpose: The one word that means no model.</para>
    /// <para>When to use: In <c>--ai-models</c>.</para>
    /// <para>Expected outcome: <c>scripted</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ScriptedName = "scripted";

    /// <summary>Every AI seat scripted, with nothing else chosen.</summary>
    /// <remarks>
    /// <para>Purpose: The default, which plays as before and reads no key.</para>
    /// <para>When to use: When no model option is given.</para>
    /// <para>Expected outcome: No model, no effort, throughput order, no doctrine choice and events mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ModelOptions Scripted = new();

    /// <summary>The model of each AI seat, or null for a scripted one.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which seats a model leads.</para>
    /// <para>When to use: Read in seat order, AI seats only.</para>
    /// <para>Expected outcome: One entry for each AI seat, or empty when none was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string?> Models { get; init; } = [];

    /// <summary>The reasoning effort of each AI seat, or null for the model's default.</summary>
    /// <remarks>
    /// <para>Purpose: Passed to each seat's model.</para>
    /// <para>When to use: Read in seat order, AI seats only.</para>
    /// <para>Expected outcome: One entry for each AI seat, or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string?> Efforts { get; init; } = [];

    /// <summary>The provider order of each AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Passed to each seat's model.</para>
    /// <para>When to use: Read in seat order, AI seats only.</para>
    /// <para>Expected outcome: One entry for each AI seat, or empty, which means throughput.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ProviderSort> Sorts { get; init; } = [];

    /// <summary>The doctrine choice of each AI seat, or null when none was given.</summary>
    /// <remarks>
    /// <para>Purpose: A seat led by a model gets a random doctrine unless one is given, and a scripted seat keeps the balanced doctrine it always had.</para>
    /// <para>When to use: Read in seat order, AI seats only.</para>
    /// <para>Expected outcome: One entry for each AI seat, or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DoctrineChoice?> Doctrines { get; init; } = [];

    /// <summary>When a model-led seat is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Events call for a consultation only when something happened. Every turn consults each turn.</para>
    /// <para>When to use: Read when the session is made.</para>
    /// <para>Expected outcome: Events unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultMode Consult { get; init; } = ConsultMode.Events;

    /// <summary>Whether any seat is led by a model.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether a key is needed and a client is made.</para>
    /// <para>When to use: Before the key is read.</para>
    /// <para>Expected outcome: False when every seat is scripted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool UsesModel => Models.Any(model => model is not null);

    /// <summary>Reads the model options.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the values of the five options into one entry for each AI seat. A single entry applies to every AI seat.</para>
    /// <para>When to use: When the command line of a <c>local</c> or <c>host</c> match is parsed.</para>
    /// <para>Expected outcome: The options. Without any of the five, <see cref="Scripted"/>.</para>
    /// <para>Exceptions: A format exception for a wrong number of entries or an unknown value.</para>
    /// </remarks>
    /// <param name="values">The option values by name.</param>
    /// <param name="aiSeats">How many AI seats the match has.</param>
    public static ModelOptions Parse(IReadOnlyDictionary<string, string> values, int aiSeats)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new ModelOptions
        {
            Models = Entries(values, "--ai-models", aiSeats, ParseModel),
            Efforts = Entries(values, "--ai-efforts", aiSeats, ParseEffort),
            Sorts = Entries(values, "--ai-sorts", aiSeats, ParseSort),
            Doctrines = Entries(values, "--ai-doctrines", aiSeats, ParseDoctrine),
            Consult = values.TryGetValue("--consult", out string? consult) ? ParseConsult(consult) : ConsultMode.Events,
        };
    }

    /// <summary>Reads one option into one entry for each AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The four lists share one rule: a single entry counts for every AI seat.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: One entry for each AI seat, or empty when the option is not given.</para>
    /// <para>Exceptions: A format exception for a wrong number of entries or an unknown value.</para>
    /// </remarks>
    /// <typeparam name="T">The type of an entry.</typeparam>
    /// <param name="values">The option values by name.</param>
    /// <param name="name">The option.</param>
    /// <param name="aiSeats">How many AI seats the match has.</param>
    /// <param name="read">Reads one entry.</param>
    private static ImmutableArray<T> Entries<T>(IReadOnlyDictionary<string, string> values, string name, int aiSeats, Func<string, string, T> read)
    {
        if (!values.TryGetValue(name, out string? text))
        {
            return [];
        }

        string[] parts = [.. text.Split(',').Select(part => part.Trim())];
        if (parts.Length != 1 && parts.Length != aiSeats)
        {
            throw new FormatException($"{name} needs one entry, or one for each of the {aiSeats} AI seats.");
        }

        ImmutableArray<T> entries = [.. parts.Select(part => read(name, part))];
        return entries.Length == 1 ? [.. Enumerable.Repeat(entries[0], aiSeats)] : entries;
    }

    /// <summary>Reads a model entry.</summary>
    /// <remarks>
    /// <para>Purpose: The text goes into a request, so it must be printable and hold no space.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The model ID, or null for a scripted seat.</para>
    /// <para>Exceptions: A format exception for an unknown value.</para>
    /// </remarks>
    /// <param name="name">The option, for the error.</param>
    /// <param name="text">The entry.</param>
    private static string? ParseModel(string name, string text)
    {
        if (string.Equals(text, ScriptedName, StringComparison.Ordinal))
        {
            return null;
        }

        return text.Length > 0 && text.All(character => character is > ' ' and <= '~')
            ? text
            : throw new FormatException($"{name} entries must be scripted or a model ID such as openai/gpt-4o.");
    }

    /// <summary>Reads a reasoning effort.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a word that the service would refuse later.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The effort, or null for the model's default.</para>
    /// <para>Exceptions: A format exception for an unknown value.</para>
    /// </remarks>
    /// <param name="name">The option, for the error.</param>
    /// <param name="text">The entry.</param>
    private static string? ParseEffort(string name, string text) =>
        string.Equals(text, "default", StringComparison.Ordinal) ? null
        : ReasoningEfforts.Known.Contains(text, StringComparer.Ordinal) ? text
        : throw new FormatException($"{name} entries must be default or one of: {string.Join(", ", ReasoningEfforts.Known)}.");

    /// <summary>Reads a provider order.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the exact names only.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The order.</para>
    /// <para>Exceptions: A format exception for an unknown value.</para>
    /// </remarks>
    /// <param name="name">The option, for the error.</param>
    /// <param name="text">The entry.</param>
    private static ProviderSort ParseSort(string name, string text) => text switch
    {
        "throughput" => ProviderSort.Throughput,
        "price" => ProviderSort.Price,
        "latency" => ProviderSort.Latency,
        _ => throw new FormatException($"{name} entries must be throughput, price or latency."),
    };

    /// <summary>Reads a doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the exact names only.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The choice.</para>
    /// <para>Exceptions: A format exception for an unknown value.</para>
    /// </remarks>
    /// <param name="name">The option, for the error.</param>
    /// <param name="text">The entry.</param>
    private static DoctrineChoice? ParseDoctrine(string name, string text) => text switch
    {
        "aggressive" => DoctrineChoice.Aggressive,
        "balanced" => DoctrineChoice.Balanced,
        "cautious" => DoctrineChoice.Cautious,
        "random" => DoctrineChoice.Random,
        _ => throw new FormatException($"{name} entries must be aggressive, balanced, cautious or random."),
    };

    /// <summary>Reads when models are consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the exact names only.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The mode.</para>
    /// <para>Exceptions: A format exception for an unknown value.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    private static ConsultMode ParseConsult(string text) => text switch
    {
        "events" => ConsultMode.Events,
        "every-turn" => ConsultMode.EveryTurn,
        _ => throw new FormatException("--consult must be events or every-turn."),
    };
}
