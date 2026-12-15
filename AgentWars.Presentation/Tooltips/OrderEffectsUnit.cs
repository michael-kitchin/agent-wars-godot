using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Tooltips;

/// <summary>One selected unit, as the effects tip reads it.</summary>
/// <remarks>
/// <para>Purpose: Movement and attack effects are worked out for each unit and then gathered into distinct words.</para>
/// <para>When to use: One for each selected unit that the pointer's order is for.</para>
/// <para>Expected outcome: The unit's type, the weather where it stands and its tags.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit's type.</param>
/// <param name="Weather">The weather on the unit's own hex.</param>
/// <param name="Tags">The weather the unit is used to.</param>
public sealed record OrderEffectsUnit(UnitType Type, WeatherState Weather, ImmutableArray<WeatherState> Tags);
