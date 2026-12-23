using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Settings;

/// <summary>Turns each preference value into the text of the settings file, and back.</summary>
/// <remarks>
/// <para>Purpose: The file holds short lower-case words, and an unknown word must give the default and be reported, so the client can log it.</para>
/// <para>When to use: When the client reads or writes its settings file.</para>
/// <para>Expected outcome: <c>Parse</c> methods return the default and set <c>known</c> to false for a word they do not know. Words match ordinally.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PreferenceTexts
{
    /// <summary>Gives the file's word for a relief value.</summary>
    /// <remarks>
    /// <para>Purpose: The launch options use the same words.</para>
    /// <para>When to use: When writing.</para>
    /// <para>Expected outcome: off, default or high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The value.</param>
    public static string Text(ReliefExaggeration relief) => relief switch
    {
        ReliefExaggeration.Off => "off",
        ReliefExaggeration.High => "high",
        _ => "default",
    };

    /// <summary>Reads a relief word.</summary>
    /// <remarks>
    /// <para>Purpose: Brings back the saved relief.</para>
    /// <para>When to use: When reading.</para>
    /// <para>Expected outcome: The value, or Default for an unknown word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="known">Whether the word was known.</param>
    public static ReliefExaggeration ParseRelief(string text, out bool known)
    {
        known = true;
        switch (text)
        {
            case "off":
                return ReliefExaggeration.Off;
            case "high":
                return ReliefExaggeration.High;
            case "default":
                return ReliefExaggeration.Default;
            default:
                known = false;
                return ReliefExaggeration.Default;
        }
    }

    /// <summary>Reads a map palette word.</summary>
    /// <remarks>
    /// <para>Purpose: Brings back the saved map palette.</para>
    /// <para>When to use: When reading.</para>
    /// <para>Expected outcome: The palette, or the default for an unknown word. The word is the palette's name, in any case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="known">Whether the word was known.</param>
    public static MapPalette ParsePalette(string text, out bool known)
    {
        known = MapPalettes.TryFind(text, out MapPalette palette);
        return palette;
    }

    /// <summary>Gives the file's word for a motion choice.</summary>
    /// <remarks>
    /// <para>Purpose: Writing the file.</para>
    /// <para>When to use: When writing.</para>
    /// <para>Expected outcome: system, reduced or full.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="motion">The choice.</param>
    public static string Text(MotionChoice motion) => motion switch
    {
        MotionChoice.Reduced => "reduced",
        MotionChoice.Full => "full",
        _ => "system",
    };

    /// <summary>Reads a motion word.</summary>
    /// <remarks>
    /// <para>Purpose: Brings back the saved Reduce motion choice.</para>
    /// <para>When to use: When reading.</para>
    /// <para>Expected outcome: The choice, or System for an unknown word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="known">Whether the word was known.</param>
    public static MotionChoice ParseMotion(string text, out bool known)
    {
        known = true;
        switch (text)
        {
            case "reduced":
                return MotionChoice.Reduced;
            case "full":
                return MotionChoice.Full;
            case "system":
                return MotionChoice.System;
            default:
                known = false;
                return MotionChoice.System;
        }
    }

    /// <summary>Gives the file's word for a rotation speed.</summary>
    /// <remarks>
    /// <para>Purpose: Writing the file.</para>
    /// <para>When to use: When writing.</para>
    /// <para>Expected outcome: slow, normal or fast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="speed">The speed.</param>
    public static string Text(RotationSpeed speed) => speed switch
    {
        RotationSpeed.Slow => "slow",
        RotationSpeed.Fast => "fast",
        _ => "normal",
    };

    /// <summary>Reads a rotation speed word.</summary>
    /// <remarks>
    /// <para>Purpose: Reading the file.</para>
    /// <para>When to use: When reading.</para>
    /// <para>Expected outcome: The speed, or Normal for an unknown word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="known">Whether the word was known.</param>
    public static RotationSpeed ParseSpeed(string text, out bool known)
    {
        known = true;
        switch (text)
        {
            case "slow":
                return RotationSpeed.Slow;
            case "fast":
                return RotationSpeed.Fast;
            case "normal":
                return RotationSpeed.Normal;
            default:
                known = false;
                return RotationSpeed.Normal;
        }
    }

    /// <summary>Gives the file's word for a window choice.</summary>
    /// <remarks>
    /// <para>Purpose: Writing the file.</para>
    /// <para>When to use: When writing.</para>
    /// <para>Expected outcome: windowed, borderless or fullscreen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="window">The choice.</param>
    public static string Text(WindowChoice window) => window switch
    {
        WindowChoice.Borderless => "borderless",
        WindowChoice.FullScreen => "fullscreen",
        _ => "windowed",
    };

    /// <summary>Reads a window word.</summary>
    /// <remarks>
    /// <para>Purpose: Reading the file.</para>
    /// <para>When to use: When reading.</para>
    /// <para>Expected outcome: The choice, or Windowed for an unknown word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="known">Whether the word was known.</param>
    public static WindowChoice ParseWindow(string text, out bool known)
    {
        known = true;
        switch (text)
        {
            case "borderless":
                return WindowChoice.Borderless;
            case "fullscreen":
                return WindowChoice.FullScreen;
            case "windowed":
                return WindowChoice.Windowed;
            default:
                known = false;
                return WindowChoice.Windowed;
        }
    }
}
