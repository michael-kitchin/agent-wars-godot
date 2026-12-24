using AgentWars.Core.Logging;
using System.Collections.Immutable;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The player's own choices for this computer, kept between runs.</summary>
/// <remarks>
/// <para>Purpose: Keeps the display, camera and sound choices in <c>user://settings.cfg</c>. They are settings of the client and never match options.</para>
/// <para>When to use: Load once at start, and save when the player changes a choice.</para>
/// <para>Expected outcome: A missing or damaged file gives the defaults and one line in the log. A save reads the file first, so keys of other sections and of later versions stay.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ClientSettings
{
    /// <summary>The file's place.</summary>
    private const string Path = "user://settings.cfg";

    /// <summary>What the minimap's tabs have chosen.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs, the row and the legend last until the client closes, from one match to the next, and are never saved.</para>
    /// <para>When to use: By the match and replay chrome, and by the map.</para>
    /// <para>Expected outcome: One model for the whole client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MinimapTabs MapModes { get; } = new();

    /// <summary>The choices now in force.</summary>
    /// <remarks>
    /// <para>Purpose: The camera, the chimes and the window read them.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: The defaults unless the file says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClientPreferences Current { get; private set; } = new();

    /// <summary>The saved relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the terrain's height scale at the start of a match.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: Default unless the file says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReliefExaggeration Relief => Current.Relief;

    /// <summary>Raised after a choice is saved.</summary>
    /// <remarks>
    /// <para>Purpose: The camera and the window apply the new choice at once.</para>
    /// <para>When to use: Subscribe while the match or the replay is on screen, and unsubscribe after.</para>
    /// <para>Expected outcome: Raised with the new choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ClientPreferences>? Changed;

    /// <summary>Gives the lower-case name of a relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: The launch options and the file use the names off, default and high.</para>
    /// <para>When to use: When writing the file or loading a map.</para>
    /// <para>Expected outcome: One of the three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The choice.</param>
    public static string NameOf(ReliefExaggeration relief) => PreferenceTexts.Text(relief);

    /// <summary>Reads the file.</summary>
    /// <remarks>
    /// <para>Purpose: Brings back the last choices.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: The settings. A missing file gives the defaults and logs one plain line, a file that cannot be read gives them and logs its error, and an unknown word logs one line and gives that choice's default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ClientSettings Load()
    {
        var settings = new ClientSettings();
        var file = new ConfigFile();
        Error error = file.Load(Path);
        if (error == Error.FileNotFound)
        {
            GameLog.Info("No settings file yet, so the defaults are used");
            return settings;
        }

        if (error != Error.Ok)
        {
            GameLog.Info("Settings file not read ({0}); using the defaults", error);
            return settings;
        }

        bool known = true;
        bool one;
        ReliefExaggeration relief = PreferenceTexts.ParseRelief(file.GetValue("display", "relief", "default").AsString(), out one);
        known &= one;
        WindowChoice window = PreferenceTexts.ParseWindow(file.GetValue("display", "window", "windowed").AsString(), out one);
        known &= one;
        RotationSpeed speed = PreferenceTexts.ParseSpeed(file.GetValue("camera", "rotation_speed", "normal").AsString(), out one);
        known &= one;
        MapPalette palette = PreferenceTexts.ParsePalette(file.GetValue("display", "palette", MapPalettes.Default.Name).AsString(), out one);
        known &= one;
        MotionChoice motion = PreferenceTexts.ParseMotion(file.GetValue("display", "motion", "system").AsString(), out one);
        known &= one;
        EffectSet effectsOff = EffectSet.Parse(file.GetValue("display", "effects_off", string.Empty).AsString(), out ImmutableArray<string> unknownEffects);
        known &= unknownEffects.IsEmpty;
        if (!known)
        {
            GameLog.Info("Settings file holds an unknown value; using the default for it");
        }

        settings.Current = new ClientPreferences
        {
            Relief = relief,
            RotationOn = file.GetValue("camera", "rotation", true).AsBool(),
            RotationSpeed = speed,
            ReadyChime = file.GetValue("sound", "ready_chime", true).AsBool(),
            EndChime = file.GetValue("sound", "end_chime", true).AsBool(),
            Volume = Math.Clamp(file.GetValue("sound", "volume", ClientPreferences.DefaultVolume).AsInt32(), 0, 100),
            Window = window,
            Nickname = AgentWars.Core.Seats.Nicknames.Normalize(file.GetValue("player", "nickname", string.Empty).AsString()),
            LastGame = file.GetValue("commanders", "last_game", string.Empty).AsString(),
            PaletteName = palette.Name,
            Motion = motion,
            OfferBattles = file.GetValue("battles", "offer", true).AsBool(),
            SaveFolder = file.GetValue("files", "save_folder", string.Empty).AsString(),
            EffectsOff = effectsOff,
        };
        MotionSetting.Choice = motion;
        LookSwitches.Use(effectsOff);
        return settings;
    }

    /// <summary>Makes the map palette follow the Map palette setting.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for the saved palette now, before anything is drawn, and again whenever the setting changes. A change takes force at once and every map on screen recolors.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: Without a <c>palette=</c> launch option the holder is asked for the saved palette now and after every change. With one, the launch option's palette stays until the setting's own name changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="launchNamed">Whether a <c>palette=</c> launch option named the palette for this run.</param>
    public ClientSettings FollowingPalette(bool launchNamed)
    {
        var follow = new PaletteFollow(launchNamed, Current.PaletteName);
        void Ask(ClientPreferences preferences)
        {
            if (follow.Next(preferences) is { } palette)
            {
                MapPaletteChoice.Process.Request(palette);
            }
        }

        Ask(Current);
        Changed += Ask;
        return this;
    }

    /// <summary>Saves the player's nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the player typed in Game Options for the next run.</para>
    /// <para>When to use: When the popover keeps a nickname.</para>
    /// <para>Expected outcome: The core's cleaned nickname under the player section, and nothing logged of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nickname">The text as typed.</param>
    public void SaveNickname(string nickname)
    {
        string cleaned = AgentWars.Core.Seats.Nicknames.Normalize(nickname);
        if (!string.Equals(cleaned, Current.Nickname, StringComparison.Ordinal))
        {
            Save(Current with { Nickname = cleaned });
        }
    }

    /// <summary>Remembers the folder of a game that the player saved or opened by hand.</summary>
    /// <remarks>
    /// <para>Purpose: The next Save or Open dialog starts there.</para>
    /// <para>When to use: After a manual save or open, outside the automatic saves.</para>
    /// <para>Expected outcome: The folder is stored when it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder of the file.</param>
    public void SaveFolder(string folder)
    {
        if (!string.Equals(folder, Current.SaveFolder, StringComparison.Ordinal))
        {
            Save(Current with { SaveFolder = folder });
        }
    }

    /// <summary>Keeps the commanders of the last game.</summary>
    /// <remarks>
    /// <para>Purpose: The next new-game screen copies from them. The text holds models and nicknames, never a key.</para>
    /// <para>When to use: When a match has started from the new-game screen.</para>
    /// <para>Expected outcome: The file holds the text under the commanders section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text of the last game.</param>
    public void SaveLastGame(string text)
    {
        if (!string.Equals(text, Current.LastGame, StringComparison.Ordinal))
        {
            Save(Current with { LastGame = text });
        }
    }

    /// <summary>Keeps a relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: The choice lasts across runs.</para>
    /// <para>When to use: When the player picks a value in Settings.</para>
    /// <para>Expected outcome: The file holds the choice. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The choice.</param>
    public void Save(ReliefExaggeration relief) => Save(Current with { Relief = relief });

    /// <summary>Keeps every choice.</summary>
    /// <remarks>
    /// <para>Purpose: Each control saves when it changes. The file is read first and only this class's keys are set, so other sections stay.</para>
    /// <para>When to use: When the player changes a control.</para>
    /// <para>Expected outcome: The file holds the choices and <see cref="Changed"/> is raised. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="preferences">The choices.</param>
    public void Save(ClientPreferences preferences)
    {
        Current = preferences with { Volume = preferences.ClampedVolume };
        MotionSetting.Choice = Current.Motion;
        LookSwitches.Use(Current.EffectsOff);
        var file = new ConfigFile();
        Error read = file.Load(Path);
        if (read != Error.Ok && read != Error.FileNotFound)
        {
            GameLog.Info("Settings file not read before saving ({0}); other keys may be lost", read);
        }

        file.SetValue("display", "relief", PreferenceTexts.Text(Current.Relief));
        file.SetValue("display", "window", PreferenceTexts.Text(Current.Window));
        file.SetValue("display", "palette", Current.PaletteName);
        file.SetValue("display", "motion", PreferenceTexts.Text(Current.Motion));
        file.SetValue("display", "effects_off", Current.EffectsOff.ToText());
        file.SetValue("camera", "rotation", Current.RotationOn);
        file.SetValue("camera", "rotation_speed", PreferenceTexts.Text(Current.RotationSpeed));
        file.SetValue("sound", "ready_chime", Current.ReadyChime);
        file.SetValue("sound", "end_chime", Current.EndChime);
        file.SetValue("sound", "volume", Current.Volume);
        file.SetValue("player", "nickname", Current.Nickname);
        file.SetValue("commanders", "last_game", Current.LastGame);
        file.SetValue("battles", "offer", Current.OfferBattles);
        file.SetValue("files", "save_folder", Current.SaveFolder);
        Error error = file.Save(Path);
        if (error != Error.Ok)
        {
            GameLog.Info("Settings file not saved ({0})", error);
        }

        Changed?.Invoke(Current);
    }
}
