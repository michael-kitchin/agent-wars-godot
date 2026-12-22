using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Support;

/// <summary>Random sources that make the anti-air shots at an air drop hit, as the Electron game's raw numbers did.</summary>
/// <remarks>
/// <para>Purpose: The Electron game gave the fire at an air drop a raw number below 1, which is always at or below the hit number, so the shot always hit. The port rolls a normal die. A parity test gives the turn these sources, so that the shot at each recorded drop hits, and the rest of the turn is compared as before.</para>
/// <para>When to use: Around the seeded sources of an exported turn, outside the sources that remember what was drawn, so that the remembered draws stay the seeded ones.</para>
/// <para>Expected outcome: Every draw passes through, except the draws at the recorded positions of those shots, which return 0.0. That rolls a 1, and a 1 always hits.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> from <see cref="IndicesOf"/> when the face of a shot is not found exactly once among the recorded combat draws.</para>
/// </remarks>
/// <param name="inner">The sources to wrap.</param>
/// <param name="forced">The positions among the combat draws of the turn that are forced to hit.</param>
internal sealed class CertainDropFire(IRandomSources inner, IReadOnlySet<int> forced) : IRandomSources
{
    /// <summary>Finds the positions of the shots at drops among the recorded combat draws.</summary>
    /// <remarks>
    /// <para>Purpose: An anti-air die with a face below 1 is a raw number, so it is a shot at a drop. Its number sits in the recorded combat draws.</para>
    /// <para>When to use: Once for each turn, before it is played.</para>
    /// <para>Expected outcome: One position for each such die.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a number is not found exactly once.</para>
    /// </remarks>
    /// <param name="result">The recorded facts of the turn, which hold the dice and the combat draws.</param>
    public static HashSet<int> IndicesOf(JsonElement result)
    {
        double[] draws = [.. result.GetProperty("combatDraws").EnumerateArray().Select(value => value.GetDouble())];
        HashSet<int> indices = [];
        foreach (JsonElement row in result.GetProperty("dice")[0].EnumerateArray())
        {
            double face = row[4].GetDouble();
            if (row[0].GetString() != "antiAir" || face >= 1)
            {
                continue;
            }

            int[] found = [.. draws.Select((value, index) => (value, index)).Where(pair => pair.value == face).Select(pair => pair.index)];
            if (found.Length != 1)
            {
                throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"The face {face:R} of a shot at a drop is among the combat draws {found.Length} times"));
            }

            indices.Add(found[0]);
        }

        return indices;
    }

    /// <summary>Wraps sources for the turn of a case.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the call of the tests.</para>
    /// <para>When to use: By the tests that resolve an exported turn.</para>
    /// <para>Expected outcome: Sources that force the recorded shots at drops.</para>
    /// <para>Exceptions: See <see cref="IndicesOf"/>.</para>
    /// </remarks>
    /// <param name="inner">The sources to wrap.</param>
    /// <param name="result">The recorded facts of the turn.</param>
    public static CertainDropFire For(IRandomSources inner, JsonElement result) => new(inner, IndicesOf(result));

    /// <summary>Opens a stream, forcing the listed positions of the combat stream.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the draws of a combat stream from its skipped draws, so that a stream opened again for the melee keeps the positions of the turn.</para>
    /// <para>When to use: By the turn, for every stream.</para>
    /// <para>Expected outcome: A source that draws from the wrapped one and returns 0.0 at a forced position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stream">The stream.</param>
    public IRandomSource Open(RandomSequence stream) =>
        new Forcing(inner.Open(stream), stream.Purpose == RandomPurpose.Combat ? forced : new HashSet<int>(), stream.SkippedDraws);

    private sealed class Forcing(IRandomSource source, IReadOnlySet<int> forced, int position) : IRandomSource
    {
        private int _position = position;

        public double NextDouble()
        {
            double value = source.NextDouble();
            return forced.Contains(_position++) ? 0.0 : value;
        }
    }
}
