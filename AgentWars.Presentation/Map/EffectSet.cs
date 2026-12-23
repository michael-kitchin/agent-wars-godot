using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Map;

/// <summary>A set of the map's visual effects, compared by its members.</summary>
/// <remarks>
/// <para>Purpose: The preferences keep the effects that the player switched off. A record of preferences compares its properties, so the set must compare by value, or an unchanged set would raise a repaint.</para>
/// <para>When to use: <see cref="ClientPreferences"/> keeps one, and <see cref="IsOn"/> combines it with the launch option.</para>
/// <para>Expected outcome: Two sets with the same members are equal. The text form is the launch option's words, comma-separated, in the order of <see cref="LookEffect"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Mask">One bit for each effect, at the effect's number.</param>
public readonly record struct EffectSet(int Mask)
{
    /// <summary>Whether the set holds an effect.</summary>
    /// <remarks>
    /// <para>Purpose: Asks about one member.</para>
    /// <para>When to use: Whenever a set is read.</para>
    /// <para>Expected outcome: True when the effect is a member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    public bool Contains(LookEffect effect) => (Mask & (1 << (int)effect)) != 0;

    /// <summary>Gives the set with one effect added or removed.</summary>
    /// <remarks>
    /// <para>Purpose: A row's box adds or removes its effect.</para>
    /// <para>When to use: When a row changes.</para>
    /// <para>Expected outcome: A new set. This one is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    /// <param name="member">Whether the effect is a member of the new set.</param>
    public EffectSet With(LookEffect effect, bool member) => new(member ? Mask | (1 << (int)effect) : Mask & ~(1 << (int)effect));

    /// <summary>Makes a set from effects.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the launch option's set into this type.</para>
    /// <para>When to use: At the start.</para>
    /// <para>Expected outcome: A set of the effects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effects">The effects.</param>
    public static EffectSet Of(IEnumerable<LookEffect> effects) => effects.Aggregate(default(EffectSet), (set, effect) => set.With(effect, true));

    /// <summary>Gives the set as the launch option's words.</summary>
    /// <remarks>
    /// <para>Purpose: The settings file stores the set as text.</para>
    /// <para>When to use: When the settings are saved.</para>
    /// <para>Expected outcome: Lowercase words in the order of <see cref="LookEffect"/>, comma-separated, and an empty text for no member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ToText() => string.Join(',', Enum.GetValues<LookEffect>().Where(Contains).Select(effect => effect.ToString().ToLowerInvariant()));

    /// <summary>Reads the set from the settings file's text.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what <see cref="ToText"/> wrote.</para>
    /// <para>When to use: When the settings are loaded.</para>
    /// <para>Expected outcome: The members that have a row in Settings. A word that names no such effect is ignored and returned in <paramref name="unknown"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    /// <param name="unknown">The words that were ignored.</param>
    public static EffectSet Parse(string? text, out ImmutableArray<string> unknown)
    {
        ImmutableArray<string>.Builder ignored = ImmutableArray.CreateBuilder<string>();
        var set = default(EffectSet);
        foreach (string word in (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            LookEffect? known = EffectRows.All.Select(row => (LookEffect?)row.Effect).FirstOrDefault(effect => string.Equals(effect.ToString(), word, StringComparison.OrdinalIgnoreCase));
            if (known is { } effect)
            {
                set = set.With(effect, true);
            }
            else
            {
                ignored.Add(word.ToString(CultureInfo.InvariantCulture));
            }
        }

        unknown = ignored.ToImmutable();
        return set;
    }

    /// <summary>Tells whether an effect is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule that combines the launch option with the saved choice. The launch option wins for the run, so a measurement stays reproducible.</para>
    /// <para>When to use: Wherever an effect is made or shown.</para>
    /// <para>Expected outcome: False when the launch option or the saved set names the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    /// <param name="launchOff">The effects that <c>effects-off=</c> names.</param>
    /// <param name="saved">The effects that the player switched off.</param>
    public static bool IsOn(LookEffect effect, IReadOnlySet<LookEffect> launchOff, EffectSet saved)
    {
        ArgumentNullException.ThrowIfNull(launchOff);
        return !launchOff.Contains(effect) && !saved.Contains(effect);
    }
}
