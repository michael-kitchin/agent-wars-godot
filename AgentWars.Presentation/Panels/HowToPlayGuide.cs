namespace AgentWars.Presentation.Panels;

/// <summary>Where the How to play guide is, and the sentences about opening it.</summary>
/// <remarks>
/// <para>Purpose: The game menu's How to play entry and the top bar's Help open one fixed page of this repository in the player's web browser, as the reference does. The page is fixed here so that no other input reaches the browser call, and the sentences are the reference's.</para>
/// <para>When to use: By the game menu's model, by the top bar and by whatever opens the page.</para>
/// <para>Expected outcome: The address, the tip of the two controls and the sentence that a failed open shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HowToPlayGuide
{
    /// <summary>The address of the guide on GitHub. The page shows "not found" until the repository is public.</summary>
    public const string Url = "https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md";

    /// <summary>The tip of How to play and of Help, from the reference.</summary>
    public const string Tip = "Open the How to play guide on GitHub in your web browser.";

    /// <summary>The sentence of the error toast when the browser could not be opened, from the reference.</summary>
    public const string FailedText = "The How to play guide could not be opened in the browser.";
}
