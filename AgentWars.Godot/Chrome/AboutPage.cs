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
    /// <para>Expected outcome: A page in the style of the Settings tab.</para>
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
        var sentence = ChromeLabels.Muted(AboutTexts.LogSentence);
        sentence.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        sentence.CustomMinimumSize = new Vector2(0f, 40f);
        form.AddWide(sentence);
        form.AddWide(SettingsRows.Heading(AboutTexts.MapDataGroup));
        // The longest credit set the dialog's width, so each credit breaks into lines at half that width.
        float width = AboutTexts.MapDataCredits.Max(credit => CreditWidth(credit.Credit)) / 2f;
        foreach (MapDataCredit credit in AboutTexts.MapDataCredits)
        {
            Label line = CreditLabel(TextLines.Break(credit.Credit, width, CreditWidth));
            SettingsRows.AddRow(form, credit.Dataset, line, FieldKind.Value);
        }
    }

    /// <summary>The size of a credit's type.</summary>
    private const int CreditFontSize = 12;

    /// <summary>Makes the label of a credit.</summary>
    /// <remarks>
    /// <para>Purpose: Every credit has the same small type, already broken into lines.</para>
    /// <para>When to use: For each map data credit.</para>
    /// <para>Expected outcome: A label that keeps its lines as they are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The credit, with its line breaks.</param>
    /// <returns>The label.</returns>
    private static Label CreditLabel(string text)
    {
        var line = new Label { Text = text, CustomMinimumSize = new Vector2(0f, 20f) };
        line.AddThemeFontSizeOverride("font_size", CreditFontSize);
        return line;
    }

    /// <summary>Measures a line of a credit in the credits' type.</summary>
    /// <remarks>
    /// <para>Purpose: The wrap and the width it aims for measure the same way.</para>
    /// <para>When to use: While the credits are broken into lines.</para>
    /// <para>Expected outcome: The width of the text on one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <returns>Its width in pixels.</returns>
    private static float CreditWidth(string text) => ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, CreditFontSize).X;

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
