using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>One value found in a state, with the member it belongs to.</summary>
/// <remarks>
/// <para>Purpose: Lets a test compare two states path by path and ask whether a member ever varies.</para>
/// <para>When to use: By <see cref="StateWalker"/>.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The place in the state, such as <c>Units[0].Origin.Terrain</c>.</param>
/// <param name="Member">The declaring type and member, such as <c>MatchUnit.IsMercenary</c>. A count adds <c>#count</c> and a list item adds <c>[]</c>.</param>
/// <param name="Text">The value as text.</param>
public sealed record StateLeaf(string Path, string Member, string Text);

/// <summary>Turns a state into a list of leaves by reflection.</summary>
/// <remarks>
/// <para>Purpose: Immutable arrays make record equality useless here, so two states are compared leaf by leaf. A new member of any type in the state shows up without an edit.</para>
/// <para>When to use: By the storage tests.</para>
/// <para>Expected outcome: One leaf for each primitive, enum, text and ID, and one count for each collection. Null is a leaf. Only public properties with a setter are walked, which covers constructor parameters of records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StateWalker
{
    /// <summary>The types that are compared by their text.</summary>
    /// <remarks>
    /// <para>Purpose: An ID is one value, so its inner parts are of no use in a path.</para>
    /// <para>When to use: By the leaf check.</para>
    /// <para>Expected outcome: Five types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<Type> IdTypes = [typeof(HexCell), typeof(UnitId), typeof(SeatId), typeof(SideCode), typeof(Owner)];

    /// <summary>Lists the leaves of a value.</summary>
    /// <remarks>
    /// <para>Purpose: Flattens a state.</para>
    /// <para>When to use: To compare or to group by member.</para>
    /// <para>Expected outcome: The leaves in walk order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="root">The value to walk.</param>
    /// <param name="skip">Members to leave out, as <c>Type.Member</c>. Empty when everything is stored.</param>
    public static List<StateLeaf> Walk(object root, IReadOnlySet<string>? skip = null)
    {
        List<StateLeaf> leaves = [];
        Visit(root, root.GetType().Name, root.GetType().Name, skip ?? new HashSet<string>(), leaves);
        return leaves;
    }

    /// <summary>Finds the first path where two values differ.</summary>
    /// <remarks>
    /// <para>Purpose: Names what a store lost.</para>
    /// <para>When to use: After a round trip.</para>
    /// <para>Expected outcome: Null when equal, otherwise a line with the path and both texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The value that was written.</param>
    /// <param name="actual">The value that was read.</param>
    /// <param name="skip">Members to leave out.</param>
    public static string? FirstDifference(object expected, object actual, IReadOnlySet<string>? skip = null)
    {
        Dictionary<string, string> read = Walk(actual, skip).ToDictionary(leaf => leaf.Path, leaf => leaf.Text, StringComparer.Ordinal);
        List<StateLeaf> written = Walk(expected, skip);
        foreach (StateLeaf leaf in written)
        {
            if (!read.TryGetValue(leaf.Path, out string? found))
            {
                return $"{leaf.Path}: expected {leaf.Text}, found nothing";
            }

            if (!string.Equals(found, leaf.Text, StringComparison.Ordinal))
            {
                return $"{leaf.Path}: expected {leaf.Text}, found {found}";
            }
        }

        HashSet<string> writtenPaths = [.. written.Select(leaf => leaf.Path)];
        string? extra = read.Keys.FirstOrDefault(path => !writtenPaths.Contains(path));
        return extra is null ? null : $"{extra}: found a value that was not written";
    }

    /// <summary>Visits one value.</summary>
    /// <remarks>
    /// <para>Purpose: Recurses into records and collections and writes a leaf for the rest.</para>
    /// <para>When to use: By <see cref="Walk"/>.</para>
    /// <para>Expected outcome: Leaves added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    /// <param name="path">Where it is.</param>
    /// <param name="member">The member it came from.</param>
    /// <param name="skip">Members to leave out.</param>
    /// <param name="leaves">The list to add to.</param>
    private static void Visit(object? value, string path, string member, IReadOnlySet<string> skip, List<StateLeaf> leaves)
    {
        if (value is null)
        {
            leaves.Add(new StateLeaf(path, member, "null"));
            return;
        }

        Type type = value.GetType();
        if (IsLeaf(value))
        {
            leaves.Add(new StateLeaf(path, member, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty));
            return;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>) && (bool)type.GetProperty("IsDefault")!.GetValue(value)!)
        {
            leaves.Add(new StateLeaf(path + "#count", member + "#count", "0"));
            return;
        }

        if (value is IEnumerable items)
        {
            VisitCollection(items, path, member, skip, leaves);
            return;
        }

        foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.CanWrite && property.GetIndexParameters().Length == 0))
        {
            string key = property.DeclaringType!.Name + "." + property.Name;
            if (skip.Contains(key))
            {
                continue;
            }

            object? child = property.GetValue(value);
            if (child is not null && !IsLeaf(child) && IsNullable(property))
            {
                // A record that may be null has no leaf of its own, so a member that is null in one sample and set in another must say which.
                leaves.Add(new StateLeaf(path + "." + property.Name + "#present", key, "present"));
            }

            Visit(child, path + "." + property.Name, key, skip, leaves);
        }
    }

    /// <summary>Says whether a value is written as one leaf.</summary>
    /// <remarks>
    /// <para>Purpose: Primitives, enums, text and IDs are leaves, and everything else is walked.</para>
    /// <para>When to use: By <see cref="Visit"/>.</para>
    /// <para>Expected outcome: True for a leaf.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    private static bool IsLeaf(object value)
    {
        Type type = value.GetType();
        return type.IsPrimitive || type.IsEnum || value is string || value is decimal || IdTypes.Contains(type);
    }

    /// <summary>Says whether a property may hold null.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the members that need a presence leaf.</para>
    /// <para>When to use: By <see cref="Visit"/>.</para>
    /// <para>Expected outcome: True for a nullable reference or a <see cref="Nullable{T}"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="property">The property.</param>
    private static bool IsNullable(PropertyInfo property) =>
        Nullable.GetUnderlyingType(property.PropertyType) is not null || new NullabilityInfoContext().Create(property).ReadState == NullabilityState.Nullable;

    /// <summary>Visits a collection.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the count, then each item or each key and value.</para>
    /// <para>When to use: By <see cref="Visit"/>.</para>
    /// <para>Expected outcome: Leaves added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The collection.</param>
    /// <param name="path">Where it is.</param>
    /// <param name="member">The member it came from.</param>
    /// <param name="skip">Members to leave out.</param>
    /// <param name="leaves">The list to add to.</param>
    private static void VisitCollection(IEnumerable items, string path, string member, IReadOnlySet<string> skip, List<StateLeaf> leaves)
    {
        List<object?> list = [.. items.Cast<object?>()];
        leaves.Add(new StateLeaf(path + "#count", member + "#count", list.Count.ToString(CultureInfo.InvariantCulture)));
        for (int index = 0; index < list.Count; index++)
        {
            object? item = list[index];
            if (item is not null && item.GetType().IsGenericType && item.GetType().GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            {
                object? key = item.GetType().GetProperty("Key")!.GetValue(item);
                string keyText = Convert.ToString(key, CultureInfo.InvariantCulture) ?? "null";
                Visit(item.GetType().GetProperty("Value")!.GetValue(item), $"{path}[{keyText}]", member + "{}", skip, leaves);
            }
            else
            {
                Visit(item, $"{path}[{index.ToString(CultureInfo.InvariantCulture)}]", member + "[]", skip, leaves);
            }
        }
    }
}
