using AgentWars.Core.Logging;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The player's own display choices, kept between runs.</summary>
/// <remarks>
/// <para>Purpose: Keeps the Relief exaggeration choice in <c>user://settings.cfg</c>. It is a display setting of the client and never a match option.</para>
/// <para>When to use: Load once at start, and save when the player changes the choice.</para>
/// <para>Expected outcome: A missing or damaged file gives Default, and one line in the log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ClientSettings
{
    /// <summary>The file's place.</summary>
    private const string Path = "user://settings.cfg";

    /// <summary>The section of the display choices.</summary>
    private const string Section = "display";

    /// <summary>The name of the relief key.</summary>
    private const string ReliefKey = "relief";

    /// <summary>The saved relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the terrain's height scale at the start of a match.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: Default unless the file says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReliefExaggeration Relief { get; private set; } = ReliefExaggeration.Default;

    /// <summary>Gives the lower-case name of a relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: The launch options and the file use the names off, default and high.</para>
    /// <para>When to use: When writing the file or loading a map.</para>
    /// <para>Expected outcome: One of the three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The choice.</param>
    public static string NameOf(ReliefExaggeration relief) => relief switch
    {
        ReliefExaggeration.Off => "off",
        ReliefExaggeration.High => "high",
        _ => "default",
    };

    /// <summary>Reads the file.</summary>
    /// <remarks>
    /// <para>Purpose: Brings back the last choice.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: The settings. A missing or damaged file gives Default and logs one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ClientSettings Load()
    {
        var settings = new ClientSettings();
        var file = new ConfigFile();
        Error error = file.Load(Path);
        if (error != Error.Ok)
        {
            GameLog.Info("Settings file not read ({0}); using the defaults", error);
            return settings;
        }

        string text = file.GetValue(Section, ReliefKey, "default").AsString();
        switch (text)
        {
            case "off":
                settings.Relief = ReliefExaggeration.Off;
                break;
            case "high":
                settings.Relief = ReliefExaggeration.High;
                break;
            case "default":
                break;
            default:
                GameLog.Info("Settings file holds an unknown relief value; using the default");
                break;
        }

        return settings;
    }

    /// <summary>Keeps a relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: The choice lasts across runs.</para>
    /// <para>When to use: When the player picks a value in Settings.</para>
    /// <para>Expected outcome: The file holds the choice. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The choice.</param>
    public void Save(ReliefExaggeration relief)
    {
        Relief = relief;
        var file = new ConfigFile();
        file.SetValue(Section, ReliefKey, NameOf(relief));
        Error error = file.Save(Path);
        if (error != Error.Ok)
        {
            GameLog.Info("Settings file not saved ({0})", error);
        }
    }
}
