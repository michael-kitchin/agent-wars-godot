using AgentWars.Godot.Chrome.Forms;
using AgentWars.Presentation.Diagnostics;
using AgentWars.Presentation.Forms;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The About tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Names the version and Godot's version, offers to show the folder of the log, and says how to send the log. It shows no path, because the folder's path holds the player's user name.</para>
/// <para>When to use: <see cref="SettingsDialog"/> adds one.</para>
/// <para>Expected outcome: The Open log folder button shows the folder in the system's file manager.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class AboutPage : VBoxContainer
{
    /// <summary>Builds the page.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the group title, the two version rows, the log row and the sentence.</para>
    /// <para>When to use: Once, from the dialog.</para>
    /// <para>Expected outcome: A page in the style of This computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AboutPage()
    {
        FormColumns form = SettingsRows.NewForm();
        AddChild(form);
        form.AddWide(SettingsRows.Heading(AboutTexts.Group));
        SettingsRows.AddRow(form, AboutTexts.VersionLabel, Value(AboutTexts.Version(ClientVersion.Informational)), FieldKind.Value);
        SettingsRows.AddRow(form, AboutTexts.GodotLabel, Value(Engine.GetVersionInfo()["string"].AsString()), FieldKind.Value);
        var open = new Button { Text = FailureTexts.OpenLogFolder, Name = "OpenLog" };
        open.Pressed += LogFolder.Open;
        SettingsRows.AddRow(form, AboutTexts.LogLabel, open, FieldKind.Button);
        var sentence = new Label { Text = AboutTexts.LogSentence, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(0f, 40f) };
        sentence.AddThemeFontSizeOverride("font_size", 12);
        sentence.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        form.AddWide(sentence);
        form.AddWide(SettingsRows.Heading(AboutTexts.MapDataGroup));
        foreach (MapDataCredit credit in AboutTexts.MapDataCredits)
        {
            var line = new Label { Text = credit.Credit, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(0f, 20f) };
            line.AddThemeFontSizeOverride("font_size", 12);
            SettingsRows.AddRow(form, credit.Dataset, line, FieldKind.Value);
        }
    }

    /// <summary>Makes a left-aligned value.</summary>
    /// <remarks>
    /// <para>Purpose: The value in the control column of a row.</para>
    /// <para>When to use: For each text row.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The value.</param>
    /// <returns>The label.</returns>
    private static Label Value(string text) => new() { Text = text };
}
