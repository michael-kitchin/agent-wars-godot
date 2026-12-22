using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Sessions.StandIns;

namespace AgentWars.Host.Runner;

/// <summary>The options of the stand-in commander, which plays a seat for a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: Reads <c>--stand-in-model</c>, <c>--stand-in-effort</c>, <c>--stand-in-sort</c> and <c>--stand-in-doctrine</c>. They take the same values as the options of the AI seats, with one entry each. The key comes only from the environment variable <see cref="KeyVariable"/>, never from the command line and never from the key of the AI seats.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse"/> for the <c>host</c> mode.</para>
/// <para>Expected outcome: A value that says whether a stand-in model is named. Without one, the host refuses the answer "stand-in".</para>
/// <para>Exceptions: <see cref="FormatException"/> when a value is not offered, or when another stand-in option is given without a model.</para>
/// </remarks>
public sealed record StandInOptions
{
    /// <summary>The environment variable that holds the stand-in's key.</summary>
    /// <remarks>
    /// <para>Purpose: A command line can be read by other programs, so the key is never an option.</para>
    /// <para>When to use: When a stand-in model is named.</para>
    /// <para>Expected outcome: <c>AGENT_WARS_STAND_IN_KEY</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KeyVariable = "AGENT_WARS_STAND_IN_KEY";

    /// <summary>The names of the options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the option reader accept them in the host mode.</para>
    /// <para>When to use: By the reader of the command line.</para>
    /// <para>Expected outcome: The four names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> OptionNames = ["--stand-in-model", "--stand-in-effort", "--stand-in-sort", "--stand-in-doctrine"];

    /// <summary>The options when none is given.</summary>
    public static readonly StandInOptions None = new();

    /// <summary>The model's identifier, or null for no stand-in.</summary>
    public string? Model { get; init; }

    /// <summary>The reasoning effort, or null for the model's default.</summary>
    public string? Effort { get; init; }

    /// <summary>How the provider is chosen.</summary>
    public ProviderSort Sort { get; init; } = ProviderSort.Throughput;

    /// <summary>The doctrine that the stand-in plays by.</summary>
    public DoctrineChoice Doctrine { get; init; } = DoctrineChoice.Random;

    /// <summary>Whether a stand-in model is named.</summary>
    public bool UsesModel => Model is not null;

    /// <summary>Reads the options.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each value with the rules of the AI seats' options.</para>
    /// <para>When to use: By <see cref="RunnerOptions.Parse"/>.</para>
    /// <para>Expected outcome: The options, or <see cref="None"/> when none is given.</para>
    /// <para>Exceptions: <see cref="FormatException"/> as described for the type.</para>
    /// </remarks>
    /// <param name="values">The options of the command line, by name.</param>
    public static StandInOptions Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.ContainsKey("--stand-in-model"))
        {
            return OptionNames.Any(values.ContainsKey) ? throw new FormatException("The stand-in options need --stand-in-model.") : None;
        }

        Dictionary<string, string> renamed = new(StringComparer.Ordinal) { ["--ai-models"] = values["--stand-in-model"] };
        foreach ((string from, string to) in new[] { ("--stand-in-effort", "--ai-efforts"), ("--stand-in-sort", "--ai-sorts"), ("--stand-in-doctrine", "--ai-doctrines") })
        {
            if (values.TryGetValue(from, out string? text))
            {
                renamed[to] = text;
            }
        }

        try
        {
            ModelOptions read = ModelOptions.Parse(renamed, 1);
            return new StandInOptions
            {
                Model = read.Models[0] ?? throw new FormatException("--stand-in-model must be a model ID such as openai/gpt-4o."),
                Effort = read.Efforts.IsDefaultOrEmpty ? null : read.Efforts[0],
                Sort = read.Sorts.IsDefaultOrEmpty ? ProviderSort.Throughput : read.Sorts[0],
                Doctrine = read.Doctrines.IsDefaultOrEmpty ? DoctrineChoice.Random : read.Doctrines[0] ?? DoctrineChoice.Random,
            };
        }
        catch (FormatException problem)
        {
            throw new FormatException(problem.Message.Replace("--ai-models", "--stand-in-model", StringComparison.Ordinal).Replace("--ai-efforts", "--stand-in-effort", StringComparison.Ordinal).Replace("--ai-sorts", "--stand-in-sort", StringComparison.Ordinal).Replace("--ai-doctrines", "--stand-in-doctrine", StringComparison.Ordinal), problem);
        }
    }

    /// <summary>Makes the session's set-up from the options and the key.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the session what it needs to answer "stand-in".</para>
    /// <para>When to use: When the session is made.</para>
    /// <para>Expected outcome: Null when no model is named or no key was read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The stand-in's own key.</param>
    internal StandInSetup? SetupFor(ApiKey? key) => Model is { } model && key is not null ? new StandInSetup(key, model, Effort, Sort, Doctrine) : null;

    /// <summary>Reads the stand-in's key from the environment.</summary>
    /// <remarks>
    /// <para>Purpose: A named model needs its own key, and the key of the AI seats is never used for it.</para>
    /// <para>When to use: By <see cref="RunnerOptions.Parse"/> when a stand-in model is named.</para>
    /// <para>Expected outcome: The key. Nothing about its text is kept in a message.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when the variable is empty or holds no usable key.</para>
    /// </remarks>
    /// <param name="environment">Reads an environment variable.</param>
    internal static ApiKey ReadKey(Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        string? text = environment(KeyVariable);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormatException($"A stand-in model is named, so the environment variable {KeyVariable} must hold an OpenRouter key.");
        }

        try
        {
            return new ApiKey(text);
        }
        catch (ArgumentException)
        {
            // The caught exception is neither logged nor passed on, so nothing about the key's text can leave this method.
            throw new FormatException($"The environment variable {KeyVariable} does not hold a usable key.");
        }
    }
}
