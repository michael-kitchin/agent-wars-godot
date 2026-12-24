using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Production;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Build;

namespace AgentWars.Godot.Play;

/// <summary>What a single hex's build popup does with its presses.</summary>
/// <remarks>
/// <para>Purpose: Hands <see cref="BuildPopupWiring"/> the host's actions in one value, within the limit on arguments.</para>
/// <para>When to use: When the build host wires a build popup.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Send">Sends an edit, or does nothing with null.</param>
/// <param name="Newest">The hex's model from the newest state, for a count (<see cref="StaleCount"/>).</param>
/// <param name="TabChosen">Switches between the Build and Hire tabs.</param>
/// <param name="Close">Closes the popup.</param>
internal sealed record SingleBuildActions(Action<SeatEdit?> Send, Func<BuildPopupModel?> Newest, Action<BuildPopupTab> TabChosen, Action Close);

/// <summary>What the multi-hex build popup does with its presses.</summary>
/// <remarks>
/// <para>Purpose: Hands <see cref="BuildPopupWiring"/> the host's actions in one value, within the limit on arguments.</para>
/// <para>When to use: When the build host wires the multi-hex popup.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Change">Takes a new template, or does nothing with null.</param>
/// <param name="Template">The newest template, for a count (<see cref="StaleCount"/>).</param>
/// <param name="SendAll">Sends edits to every selected hex.</param>
/// <param name="Close">Closes the popup.</param>
internal sealed record MultiBuildActions(Action<ImmutableArray<QueueEntry>?> Change, Func<ImmutableArray<QueueEntry>> Template, Action<ImmutableArray<SeatEdit>> SendAll, Action Close);

/// <summary>Connects a build popup's presses to the edits they make.</summary>
/// <remarks>
/// <para>Purpose: Keeps the build host to choosing and showing popups. Every edit is built in Presentation, and a count is applied to the newest queue, because a field also sends when its popup is drawn again.</para>
/// <para>When to use: By <see cref="BuildHost"/> each time it makes a popup.</para>
/// <para>Expected outcome: Each event of the popup is connected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BuildPopupWiring
{
    /// <summary>Connects a single hex's build popup.</summary>
    /// <remarks>
    /// <para>Purpose: Each press sends one queue edit.</para>
    /// <para>When to use: When the host makes a build popup.</para>
    /// <para>Expected outcome: The popup's events are connected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popup">The popup.</param>
    /// <param name="model">The model it was drawn from.</param>
    /// <param name="on">What to do.</param>
    public static void Wire(BuildPopup popup, BuildPopupModel model, SingleBuildActions on)
    {
        popup.HireEdit += edit => on.Send(edit);
        popup.TabChosen += on.TabChosen;
        popup.CloseRequested += on.Close;
        popup.AddPressed += () => on.Send(BuildQueueChange.Add(model));
        popup.ItemChosen += (row, item) => on.Send(BuildQueueChange.SetItem(model, row, item));
        popup.CountEntered += (row, text) => on.Send(StaleCount.ForQueue(model, on.Newest(), row, text));
        popup.RemovePressed += row => on.Send(BuildQueueChange.Remove(model, row));
        popup.KeepChanged += keep => on.Send(BuildQueueChange.Keep(model, keep));
    }

    /// <summary>Connects the multi-hex build popup.</summary>
    /// <remarks>
    /// <para>Purpose: Each press makes a new template that is written to every selected hex.</para>
    /// <para>When to use: When the host makes a multi-hex build popup.</para>
    /// <para>Expected outcome: The popup's events are connected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popup">The popup.</param>
    /// <param name="model">The model it was drawn from.</param>
    /// <param name="on">What to do.</param>
    public static void Wire(MultiBuildPopup popup, MultiBuildModel model, MultiBuildActions on)
    {
        popup.CloseRequested += on.Close;
        popup.AddPressed += () => on.Change(MultiBuildChange.Add(model));
        popup.ItemChosen += (row, item) => on.Change(MultiBuildChange.SetItem(model, row, item));
        popup.CountEntered += (row, text) => on.Change(StaleCount.ForTemplate(model, on.Template(), row, text));
        popup.RemovePressed += row => on.Change(MultiBuildChange.Remove(model, row));
        popup.KeepChanged += keep => on.SendAll(MultiBuildChange.Keep(model, keep));
    }
}
