namespace AgentWars.Presentation.Players;

/// <summary>What this client is, and the state of the match around it.</summary>
/// <remarks>
/// <para>Purpose: The facts that are not rows: this client's seat and role, the door, the turn and the stand-in.</para>
/// <para>When to use: In a <see cref="PlayersFeed"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlayersFeedContext
{
    /// <summary>This client's seat, or null when it holds none.</summary>
    /// <remarks>
    /// <para>Purpose: Marks this client's own row and keeps its own seat out of the dropped-player banner and the leave check.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it from each view's viewer; <see cref="PlayersFeedModel"/> and <see cref="BannersFeed.Of"/> read it.</para>
    /// <para>Expected outcome: The seat's number; null for an observer and before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? OwnSeat { get; init; }

    /// <summary>Whether this computer hosts the match.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the host badge, the door controls and which leave wording applies.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it when it is made, from the kind of session; <see cref="PlayersFeedModel"/> reads it.</para>
    /// <para>Expected outcome: True on the hosting computer; false on a guest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Hosting { get; init; }

    /// <summary>Whether this client has the controls of the player in control.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the seat controls, the copy and save buttons and the drop question are offered.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it when it is made, and again from each players message; <see cref="PlayersFeedModel"/> and <see cref="BannersFeed.Of"/> read it.</para>
    /// <para>Expected outcome: True for the player in control; false for every other client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether the host is a program with no player of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out the host badge and the door controls when nobody plays at the host.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it from each players message; <see cref="PlayersFeedModel"/> reads it, and <c>PlayedMatch</c> reads it for the options.</para>
    /// <para>Expected outcome: True for a dedicated host; false, set when the feed is made, otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the door that lets players in is open, which only the hosting computer knows.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between the open and stop buttons and the closed-door note, and allows copying the join address.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it from the door's state; <see cref="PlayersFeedModel"/> passes it to the Players tab.</para>
    /// <para>Expected outcome: True while players can join; false while the door is closed, and always false on a guest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool DoorOpen { get; init; }

    /// <summary>The address that other players join by, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player in control copy the address to pass on.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it to the guest's own address, or to the host's address on the hosting computer; <see cref="PlayersFeedModel"/> passes it to the Players tab and <c>MatchPlayers</c> copies it.</para>
    /// <para>Expected outcome: A host name or address with its port; null disables the copy button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? JoinAddress { get; init; }

    /// <summary>The number of the turn on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Words the drop question with the turn it applies to.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it from each view; <see cref="PlayersFeedModel"/> passes it to the drop dialog.</para>
    /// <para>Expected outcome: The turn number; 0 before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Turn { get; init; }

    /// <summary>Whether a tactical battle is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Words the drop question and the pause banners for a paused battle.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it from each view; <see cref="PlayersFeedModel"/> and <see cref="BannersFeed.Of"/> read it.</para>
    /// <para>Expected outcome: True while a battle is shown; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool InBattle { get; init; }

    /// <summary>The stand-in commander's description, or null when none is set up.</summary>
    /// <remarks>
    /// <para>Purpose: Offers the stand-in answer in the drop question and describes who would play.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it on the hosting computer; a guest cannot know it and sets <see cref="StandInUnknown"/> instead. <see cref="PlayersFeedModel"/> passes it to the drop dialog.</para>
    /// <para>Expected outcome: A description of the stand-in's model and settings; null when none is set up or this client cannot tell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? StandIn { get; init; }

    /// <summary>Whether this client cannot tell if a stand-in is set up, and leaves the host to refuse.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a guest offer the stand-in answer and leave the host to refuse it when there is none.</para>
    /// <para>When to use: <c>MatchPlayers</c> sets it to true on a guest; <see cref="PlayersFeedModel"/> offers the stand-in answer when it is true or <see cref="StandIn"/> is set.</para>
    /// <para>Expected outcome: True on a guest; false on the hosting computer, which knows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandInUnknown { get; init; }
}
