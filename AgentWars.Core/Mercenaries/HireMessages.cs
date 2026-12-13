namespace AgentWars.Core.Mercenaries;

/// <summary>The texts of hire refusals.</summary>
/// <remarks>
/// <para>Purpose: Keeps the reference's wording in one place for the hire rules and orders.</para>
/// <para>When to use: By the hire rules, orders and their tests.</para>
/// <para>Expected outcome: Constant texts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HireMessages
{
    /// <summary>Refusal for a seat that is out.</summary>
    /// <remarks>
    /// <para>Purpose: Only a seat still in may hire.</para>
    /// <para>When to use: When a seat that is out places an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotActive = "Only a side still in the match can hire.";

    /// <summary>Refusal outside planning.</summary>
    /// <remarks>
    /// <para>Purpose: Orders change only while seats plan.</para>
    /// <para>When to use: When the phase is not planning.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotPlanning = "Hire orders can only be changed during planning.";

    /// <summary>Refusal for a hex that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot hire where it has not been.</para>
    /// <para>When to use: When placing an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotExplored = "You have not explored this hex.";

    /// <summary>Refusal for another seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: The home of a seat that is still in is closed.</para>
    /// <para>When to use: When placing an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OtherHome = "You cannot hire in another side's home region.";

    /// <summary>Refusal for a hex with nothing to hire.</summary>
    /// <remarks>
    /// <para>Purpose: Covers a hex that is not on the map.</para>
    /// <para>When to use: When placing an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NothingHere = "No mercenaries can be hired here.";

    /// <summary>Refusal for a bad count.</summary>
    /// <remarks>
    /// <para>Purpose: A raise holds 1 to 99 units.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Count = "Count must be a whole number from 1 to 99.";

    /// <summary>Refusal for a missing order.</summary>
    /// <remarks>
    /// <para>Purpose: Removing an order that does not exist.</para>
    /// <para>When to use: When removing an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrderMissing = "That hire order no longer exists.";

    /// <summary>Refusal for a hex that another side holds.</summary>
    /// <remarks>
    /// <para>Purpose: Raising needs a hex with no other side's units.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Occupied = "Mercenaries can be raised only where no other side has units.";

    /// <summary>Refusal for a hex that another side fortified.</summary>
    /// <remarks>
    /// <para>Purpose: Fortifications close the hex.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Fortified = "Another side's fortifications hold this hex.";

    /// <summary>Refusal for a hex with no raise capacity.</summary>
    /// <remarks>
    /// <para>Purpose: No unit type fits the hex's capacity.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoCapacity = "This hex has too little production to raise a unit.";

    /// <summary>Refusal for a unit type the hex cannot raise.</summary>
    /// <remarks>
    /// <para>Purpose: The type is not among the hex's options.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WrongType = "That unit type cannot be raised here.";

    /// <summary>Refusal for a unit that cannot be rehired.</summary>
    /// <remarks>
    /// <para>Purpose: Also covers a Neutral unit that the seat cannot see.</para>
    /// <para>When to use: When placing a rehire.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotEligible = "That unit is not a Neutral unit you can see and rehire.";

    /// <summary>Refusal for a second order on one unit.</summary>
    /// <remarks>
    /// <para>Purpose: A unit is rehired once.</para>
    /// <para>When to use: When placing a rehire.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AlreadyOrdered = "You already have an order to rehire that unit.";

    /// <summary>Refusal for too few credits.</summary>
    /// <remarks>
    /// <para>Purpose: The fee is more than the balance.</para>
    /// <para>When to use: When placing an order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ShortCredits = "Not enough credits.";

    /// <summary>Refusal for too little capacity.</summary>
    /// <remarks>
    /// <para>Purpose: The order is more than the hex has left.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ShortProduction = "Not enough production capacity.";

    /// <summary>Refusal for both shortages.</summary>
    /// <remarks>
    /// <para>Purpose: Credits and capacity are both too low.</para>
    /// <para>When to use: When placing a raise.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ShortBoth = "Not enough credits or production capacity.";

    /// <summary>Note for a hex whose credits are all spent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander that no raise fits its credits, though the hex has capacity.</para>
    /// <para>When to use: When listing what a hex offers.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AllocatedCredits = "All credits allocated.";

    /// <summary>Note for a hex whose capacity is all spent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander that no raise fits the capacity, though it has credits.</para>
    /// <para>When to use: When listing what a hex offers.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AllocatedCapacity = "All production capacity allocated.";

    /// <summary>Note for a hex whose credits and capacity are both spent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander that no raise fits either limit.</para>
    /// <para>When to use: When listing what a hex offers.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AllocatedBoth = "All credits and production capacity allocated.";
}
