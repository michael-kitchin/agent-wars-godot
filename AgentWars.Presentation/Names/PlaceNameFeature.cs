using System.Collections.Immutable;

namespace AgentWars.Presentation.Names;

/// <summary>One named place of the pack.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelFeature</c>. It holds what the rules need to decide whether, where and how the name is written.</para>
/// <para>When to use: Read from <see cref="PlaceNamePack"/>.</para>
/// <para>Expected outcome: A feature with at least one anchor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlaceNameFeature
{
    /// <summary>The feature's id, which is unique in the pack and is the last tie-break of every order.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the feature across frames and breaks ties when names are ordered.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack. <see cref="PlaceNamePlacement"/> remembers the chosen anchor by it, <see cref="PlaceNameFrame"/> keys the shifts and the drawn name by it, and the orders compare it last, ordinally.</para>
    /// <para>Expected outcome: A non-empty id from the pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>The kind of place that the feature names, such as a country, a state or a sea.</summary>
    /// <remarks>
    /// <para>Purpose: Decides at which zooms the name shows, how it is styled, and its place in the draw order.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack, and read by <see cref="PlaceNameRules"/> for the candidate test, the style and the opacity, and by <see cref="PlaceNamePlacement"/> as the first key of its order.</para>
    /// <para>Expected outcome: A <see cref="PlaceNameKind"/>, whose member order is the order in which names are placed and painted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameKind Kind { get; init; }

    /// <summary>The feature's name as the pack stores it.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the words that are written for the feature.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack. <see cref="PlaceNameRules.DisplayText"/> turns it into the text to write, and <see cref="CityNameMatch"/> compares a state's name with the city names.</para>
    /// <para>Expected outcome: A non-empty name, in its stored case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The feature's rank in the pack, where a smaller rank is placed first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the more important names of a kind claim their room before the others.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack, and read by <see cref="PlaceNamePlacement"/> as the second key of its order, after the kind.</para>
    /// <para>Expected outcome: A finite number. Smaller ranks go first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Rank { get; init; }

    /// <summary>The map zoom from which the name may show.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps small places from crowding the map at wide zooms.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack, and read by <see cref="PlaceNameRules.IsCandidate"/> with a delay or slack for each kind, and by <see cref="PlaceNamePlacement"/> as the third key of its order.</para>
    /// <para>Expected outcome: A finite zoom level. A country and a large sea wait one zoom past it, a narrow water two, and a state or a small water may show from 1.5 zooms before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double MinZoom { get; init; }

    /// <summary>The places where the name may be written, the main one first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a name move to another piece of its feature when the main place is off the screen or taken.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack, with at least one anchor. <see cref="PlaceNamePlacement"/> projects each anchor and picks one, and <see cref="PlaceNameFrame"/> passes the chosen one to the drawn name.</para>
    /// <para>Expected outcome: One or more <see cref="PlaceNameAnchor"/> values. An anchor after the first is used only when its radius is at least the text's height on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlaceNameAnchor> Anchors { get; init; }

    /// <summary>Whether the feature is a strait or other narrow water, which has no size test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a narrow water show by zoom alone, because it never has the room that the size test asks for.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack, and read by <see cref="PlaceNameRules.IsCandidate"/>.</para>
    /// <para>Expected outcome: True skips the room test and waits two zooms past <see cref="MinZoom"/>. False uses the kind's usual test.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Narrow { get; init; }

    /// <summary>The box of longitudes and latitudes around the feature's anchors.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the frame drop a feature that is nowhere near the view before any anchor is projected.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePack"/> when it reads a feature of the pack from the smallest and largest longitude and latitude of <see cref="Anchors"/>, and read by <see cref="GeographicView.Meets"/>.</para>
    /// <para>Expected outcome: A <see cref="PlaceNameBounds"/> in degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameBounds Bounds { get; init; }

    /// <summary>The largest radius of any anchor, in meters.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>largestAnchorRadiusM</c>. The largest piece decides whether the feature has room.</para>
    /// <para>When to use: By the rules and by the order of placement.</para>
    /// <para>Expected outcome: The largest radius, or 0 when none is above 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double LargestRadiusMeters => Anchors.Select(anchor => anchor.RadiusMeters).Prepend(0.0).Max();
}
