using System.Text;

namespace AgentWars.Presentation.Lobby;

/// <summary>Words the file name of a saved match.</summary>
/// <remarks>
/// <para>Purpose: The Save dialog suggests a name from the map and the turn, and whatever the player types is made safe on both systems.</para>
/// <para>When to use: When the Save dialog opens and when it returns a file.</para>
/// <para>Expected outcome: A name that ends in <c>.agentwars</c> and holds no character that a file name may not hold on Windows or Linux.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SaveFileName
{
    /// <summary>The extension of a saved match, the reference's.</summary>
    public const string Extension = ".agentwars";

    /// <summary>The characters that are replaced, the same on every system.</summary>
    private static readonly char[] Forbidden = [.. Path.GetInvalidFileNameChars(), '<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>Suggests a name.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the player a name that says what the file holds.</para>
    /// <para>When to use: When the Save dialog opens.</para>
    /// <para>Expected outcome: "{Map} turn {N}.agentwars", or "{Map} turn {N} battle turn {T}.agentwars" inside a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapName">The name of the map.</param>
    /// <param name="turn">The turn of the match.</param>
    /// <param name="battleBeat">The beat of the open battle, or null on the world map.</param>
    public static string Suggest(string mapName, int turn, int? battleBeat)
    {
        ArgumentNullException.ThrowIfNull(mapName);
        string battle = battleBeat is { } beat ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $" battle turn {beat}") : string.Empty;
        return WithExtension(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{mapName} turn {turn}{battle}"));
    }

    /// <summary>Makes a name safe and gives it the extension.</summary>
    /// <remarks>
    /// <para>Purpose: A name the player typed may hold a character that one system refuses.</para>
    /// <para>When to use: When the Save dialog returns a file.</para>
    /// <para>Expected outcome: Each forbidden character becomes a hyphen, trailing dots and spaces go, and the extension is added unless the name already ends in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">The name that was chosen, without its folder.</param>
    public static string WithExtension(string chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        bool has = chosen.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
        string stem = has ? chosen[..^Extension.Length] : chosen;
        var builder = new StringBuilder(stem.Length);
        foreach (char character in stem)
        {
            builder.Append(char.IsControl(character) || Array.IndexOf(Forbidden, character) >= 0 ? '-' : character);
        }

        string safe = builder.ToString().TrimEnd('.', ' ');
        return (safe.Length == 0 ? "match" : safe) + Extension;
    }
}
