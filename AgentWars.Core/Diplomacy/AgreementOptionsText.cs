using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Core.Text;

namespace AgentWars.Core.Diplomacy;

/// <summary>Reads and writes the agreement options as text.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementOptions.ts</c>: a request that is damaged reads as the default, a stored row that is damaged reads as unlimited, and a row from before the rename keeps its unlimited kinds.</para>
/// <para>When to use: When a start request names options, and when the options are written to or read from the match file.</para>
/// <para>Expected outcome: Options with an allowance for every kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementOptionsText
{
    /// <summary>The old word that meant unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: Older saves wrote <c>default</c> for what is now <c>unlimited</c>.</para>
    /// <para>When to use: When an allowance is read.</para>
    /// <para>Expected outcome: The text <c>default</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string LegacyUnlimited = "default";

    /// <summary>The options of a row that is missing or damaged.</summary>
    /// <remarks>
    /// <para>Purpose: Older saves keep their rules by reading as unlimited.</para>
    /// <para>When to use: When a stored value cannot be read.</para>
    /// <para>Expected outcome: Every kind unlimited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static AgreementOptions UnlimitedOptions { get; } = AgreementOptions.All(AgreementAllowance.Unlimited);

    /// <summary>Reads the options that a start request names.</summary>
    /// <remarks>
    /// <para>Purpose: A kind that is not listed or not an allowance reads as the default, kind by kind.</para>
    /// <para>When to use: When a match is started or the options are changed.</para>
    /// <para>Expected outcome: The options, with <see cref="AgreementOptions.Default"/> where nothing valid was named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value of the request, or null.</param>
    public static AgreementOptions ForRequest(JsonElement? value) => Read(value, AgreementAllowance.Limited);

    /// <summary>Reads the options from the stored row.</summary>
    /// <remarks>
    /// <para>Purpose: A row that is missing or does not parse reads as unlimited.</para>
    /// <para>When to use: When the match file is read.</para>
    /// <para>Expected outcome: The options, with unlimited kinds where nothing valid was stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The stored text, or null when there is no row.</param>
    public static AgreementOptions FromStored(string? raw)
    {
        if (raw is null)
        {
            return UnlimitedOptions;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(raw);
            return Read(document.RootElement.Clone(), AgreementAllowance.Unlimited);
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "The stored options for agreements are not valid JSON, so nothing is limited");
            return UnlimitedOptions;
        }
    }

    /// <summary>Writes the options as the stored row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>JSON.stringify</c> of the options, with the kinds in the reference's order.</para>
    /// <para>When to use: When the match file is written.</para>
    /// <para>Expected outcome: The JSON text of an object with every kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    public static string ToStored(AgreementOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return ReferenceJson.Write(AgreementNames.Kinds.Select(kind => new KeyValuePair<string, object?>(AgreementNames.Of(kind), AgreementNames.Of(options.For(kind)))).ToList());
    }

    /// <summary>Tells whether a value names a valid allowance for every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the guard that a request must pass before it replaces the options.</para>
    /// <para>When to use: When a request carries options.</para>
    /// <para>Expected outcome: True for an object whose every kind holds an allowance word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value.</param>
    public static bool IsOptions(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object
        && AgreementNames.Kinds.All(kind => value.TryGetProperty(AgreementNames.Of(kind), out JsonElement allowance)
            && allowance.ValueKind == JsonValueKind.String
            && AgreementNames.TryParseAllowance(allowance.GetString()) is not null);

    /// <summary>Reads options with a fallback for each kind that is missing or invalid.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the rule of the request and the stored row.</para>
    /// <para>When to use: By <see cref="ForRequest"/> and <see cref="FromStored"/>.</para>
    /// <para>Expected outcome: The options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value, or null.</param>
    /// <param name="fallback">The allowance of a kind that has no valid word.</param>
    private static AgreementOptions Read(JsonElement? value, AgreementAllowance fallback) =>
        AgreementNames.Kinds.Aggregate(AgreementOptions.All(fallback), (options, kind) => options.With(kind, Allowance(value, kind, fallback)));

    /// <summary>Reads the allowance of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the old word into unlimited and any other unknown word into the fallback.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The allowance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value, or null.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="fallback">The allowance when nothing valid is named.</param>
    private static AgreementAllowance Allowance(JsonElement? value, AgreementKind kind, AgreementAllowance fallback)
    {
        if (value is not { ValueKind: JsonValueKind.Object } record
            || !record.TryGetProperty(AgreementNames.Of(kind), out JsonElement named)
            || named.ValueKind != JsonValueKind.String)
        {
            return fallback;
        }

        string? word = named.GetString();
        return string.Equals(word, LegacyUnlimited, StringComparison.Ordinal) ? AgreementAllowance.Unlimited : AgreementNames.TryParseAllowance(word) ?? fallback;
    }
}
