using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Core.Text;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Commanders;

/// <summary>The question that Start asks when an AI side has no model or no key.</summary>
/// <remarks>
/// <para>Purpose: The reference asks before it starts a game with no models. Here the built-in commander plays every side that has no model or no key, so the question names how many.</para>
/// <para>When to use: When Start is pressed on the new-game screen.</para>
/// <para>Expected outcome: A heading, a sentence and the text of the answer that starts the match, or nothing to ask.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The title of the question.</param>
/// <param name="Copy">The sentence.</param>
/// <param name="Confirm">The text of the button that starts.</param>
public sealed record StartQuestion(string Heading, string Copy, string Confirm)
{
    /// <summary>The title of the question.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own title for this question.</para>
    /// <para>When to use: In every question.</para>
    /// <para>Expected outcome: "No models set".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Title = "No models set";

    /// <summary>Works out whether to ask, and what.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the AI sides that cannot be led by a model.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: Null when there is no AI side, or every AI side has a model and a key. Otherwise the question with the two counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The new-game screen's choices.</param>
    public static StartQuestion? For(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        int total = 0;
        int without = 0;
        for (int index = 0; index < model.Rows.Length; index++)
        {
            if (model.Rows[index].Kind != SeatKind.Ai)
            {
                continue;
            }

            total++;
            without += model.CommanderAt(index).CanPlan ? 0 : 1;
        }

        if (without == 0)
        {
            return null;
        }

        string sides = without == total && total == 1
            ? "The AI side has no model or key."
            : string.Create(CultureInfo.InvariantCulture, $"{without} of {total} AI sides have no model or key.");
        return new StartQuestion(Title, sides + " The built-in commander plays " + Counted.Word(without, "it", "them") + ". Start anyway?", "Start");
    }
}
