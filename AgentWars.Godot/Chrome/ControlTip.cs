using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Gives a control a tip in Electron's style.</summary>
/// <remarks>
/// <para>Purpose: Godot's own tooltip differs in delay, look and wrapping, so no control uses <c>TooltipText</c>. A control registers a provider here, and <see cref="TooltipLayer"/> shows it. A disabled control shows its tip too.</para>
/// <para>When to use: <c>control.SetTip(...)</c> once when the control is made, with a provider when the sentence changes.</para>
/// <para>Expected outcome: The control shows its tip after the pointer rests on it for a second.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ControlTip
{
    /// <summary>The tip provider of each control that has one.</summary>
    private static readonly Dictionary<Control, Func<TipText?>> Providers = [];

    /// <summary>The controls that have a tip, with their providers.</summary>
    /// <remarks>
    /// <para>Purpose: The layer finds the hovered control among them.</para>
    /// <para>When to use: By <see cref="TooltipLayer"/>.</para>
    /// <para>Expected outcome: A snapshot of the registry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyDictionary<Control, Func<TipText?>> Registered => Providers;

    /// <summary>Registers a provider for a control.</summary>
    /// <remarks>
    /// <para>Purpose: The provider runs when the tip opens and while it shows, so it can change with the control's state. A null or empty tip shows nothing.</para>
    /// <para>When to use: When the control is made.</para>
    /// <para>Expected outcome: Replaces an earlier provider of the same control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="provider">Gives the tip.</param>
    public static void SetTip(this Control control, Func<TipText?> provider)
    {
        control.TooltipText = string.Empty;
        Providers[control] = provider;
    }

    /// <summary>Registers a fixed sentence for a control.</summary>
    /// <remarks>
    /// <para>Purpose: The common case.</para>
    /// <para>When to use: When the sentence never changes.</para>
    /// <para>Expected outcome: The tip is the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="sentence">The sentence.</param>
    public static void SetTip(this Control control, string sentence)
    {
        TipText tip = TipText.Plain(sentence);
        control.SetTip(() => tip);
    }

    /// <summary>Registers the sentence of a kind of control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: For controls with a fixed sentence.</para>
    /// <para>Expected outcome: The tip is the sentence of the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="kind">The kind.</param>
    public static void SetTip(this Control control, ControlTipKind kind) => control.SetTip(ControlTips.Text(kind));

    /// <summary>Registers a sentence that changes.</summary>
    /// <remarks>
    /// <para>Purpose: Aim or Stop, show or hide.</para>
    /// <para>When to use: When the sentence depends on the control's state.</para>
    /// <para>Expected outcome: The tip is the provider's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="sentence">Gives the sentence, or null for no tip.</param>
    public static void SetTip(this Control control, Func<string?> sentence) =>
        control.SetTip(() => sentence() is { } text ? TipText.Plain(text) : null);

    /// <summary>Takes a control's tip away.</summary>
    /// <remarks>
    /// <para>Purpose: Some controls have no tip in Electron.</para>
    /// <para>When to use: Rarely.</para>
    /// <para>Expected outcome: The control shows nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    public static void ClearTip(this Control control) => Providers.Remove(control);

    /// <summary>Forgets the controls that Godot has freed.</summary>
    /// <remarks>
    /// <para>Purpose: A popup that is freed must not stay in the registry.</para>
    /// <para>When to use: Now and then, by the layer.</para>
    /// <para>Expected outcome: Only valid controls remain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void Prune()
    {
        foreach (Control control in Providers.Keys.Where(control => !GodotObject.IsInstanceValid(control)).ToList())
        {
            Providers.Remove(control);
        }
    }
}
