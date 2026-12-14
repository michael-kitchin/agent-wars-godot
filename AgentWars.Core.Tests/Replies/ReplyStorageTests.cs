using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Stores the subscriptions and memory updates of a reply.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's memory update tests that apply to a world map consultation, and the subscription replacement.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyStorageTests
{
    /// <summary>Builds memory write updates from key and tier pairs.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests short lists of writes that all carry the same content.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One write for each pair, with the text content "text".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The key and tier of each write.</param>
    /// <returns>The writes, in the order given.</returns>
    private static ImmutableArray<MemoryUpdate> Writes(params (string Key, string Tier)[] rows) => [.. rows.Select(row => new MemoryUpdate(true, row.Key, "text", row.Tier))];

    /// <summary>A write is stored and a later delete removes it, and a delete of a key that was never stored is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the basic memory cycle of a consultation.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One write is applied with no drops, one delete is applied and the ghost key gives the not-found reason, and the memory holds no entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWriteStoresTheEntryWithTheTurnAndADeleteRemovesIt()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        ConsultWorkspace workspace = fixture.Workspace();

        (int applied, ImmutableArray<string> drops) = ReplyStorage.ApplyMemory(workspace, Writes(("plan", "persistent")), false, true);
        (int deleted, ImmutableArray<string> missing) = ReplyStorage.ApplyMemory(workspace, [new MemoryUpdate(false, "plan", string.Empty, null), new MemoryUpdate(false, "ghost", string.Empty, null)], false, true);

        Assert.Equal(1, applied);
        Assert.Empty(drops);
        Assert.Equal(1, deleted);
        Assert.Equal("Memory ghost: Memory not found: ghost", Assert.Single(missing));
        Assert.Empty(fixture.MemoryIn(workspace).Entries);
    }

    /// <summary>Writes with no tier, a key with a space, content of 501 characters and empty content are all refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the validation reasons of memory writes.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The four reasons name each key in order, with the tier, key, length and empty content wording of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWriteNeedsATierAndTheBadKeyAndLongContentAreRefused()
    {
        ConsultWorkspace workspace = ReplyFixture.Create().Workspace();

        (_, ImmutableArray<string> drops) = ReplyStorage.ApplyMemory(
            workspace,
            [new MemoryUpdate(true, "a", "x", null), new MemoryUpdate(true, "bad key", "x", "stored"), new MemoryUpdate(true, "b", new string('x', 501), "stored"), new MemoryUpdate(true, "c", string.Empty, "stored")],
            false,
            true);

        Assert.Equal(
            ["Memory a: write requires tier", "Memory bad key: Key must be alphanumeric with underscores and hyphens only", "Memory b: Content exceeds 500 character limit (501 characters provided)", "Memory c: Content cannot be empty"],
            drops);
    }

    /// <summary>A sixth persistent write pushes out the oldest entry, while a sixteenth stored write is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the capacity rules of the two memory tiers.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The persistent tier keeps five entries without the first key, and the stored tier refuses the extra write with the full-memory reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFullPersistentTierGivesUpItsOldestEntryAndAFullStoredTierRefuses()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        ConsultWorkspace workspace = fixture.Workspace();
        ReplyStorage.ApplyMemory(workspace, Writes(("a", "persistent"), ("b", "persistent"), ("c", "persistent"), ("d", "persistent"), ("e", "persistent")), false, true);

        (int applied, _) = ReplyStorage.ApplyMemory(workspace, Writes(("f", "persistent")), false, true);

        Assert.Equal(1, applied);
        Assert.DoesNotContain(fixture.MemoryIn(workspace).Entries, entry => entry.Key == "a");
        Assert.Equal(5, fixture.MemoryIn(workspace).Entries.Length);

        ConsultWorkspace stored = fixture.Workspace();
        ReplyStorage.ApplyMemory(stored, [.. Enumerable.Range(0, 15).Select(index => new MemoryUpdate(true, $"k{index}", "x", "stored"))], false, true);
        (int none, ImmutableArray<string> refused) = ReplyStorage.ApplyMemory(stored, Writes(("extra", "stored")), false, true);

        Assert.Equal(0, none);
        Assert.Equal("Memory extra: Stored memory full (15/15). Delete a stored memory or promote an important one to 'persistent' tier.", Assert.Single(refused));
    }

    /// <summary>Memory updates in a battle, or with the memory tool group off, apply nothing and give one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two cases in which the reader accepts the field but the host will not store it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The battle and disabled cases each give their one reason, and an empty list in a battle gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleAndADisabledGroupApplyNothingWithOneReason()
    {
        ConsultWorkspace workspace = ReplyFixture.Create().Workspace();

        Assert.Equal(["memoryUpdates dropped: not accepted in battle"], ReplyStorage.ApplyMemory(workspace, Writes(("a", "stored")), true, true).Drops);
        Assert.Equal(["memoryUpdates dropped: memory tool group is disabled."], ReplyStorage.ApplyMemory(workspace, Writes(("a", "stored")), false, false).Drops);
        Assert.Empty(ReplyStorage.ApplyMemory(workspace, [], true, false).Drops);
    }

    /// <summary>A reply's callbacks replace the stored subscriptions with their parameters and turn, and an empty list clears them.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the replacement rule of callback subscriptions.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Two subscriptions are stored with the parameters {"n":3} and {"side":"a2"} and the current turn, and an empty list stores none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SubscriptionsAreReplacedAndAnEmptyReplyClearsThem()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        ConsultWorkspace workspace = fixture.Workspace();
        ParsedReply reply = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"callbacks\":[\"turns(3)\",\"unit_destroyed: a2\"]}")!;

        Assert.Equal(2, ReplyStorage.ApplyCallbacks(workspace, reply.Callbacks));
        ImmutableArray<CallbackSubscription> stored = fixture.MemoryIn(workspace).Callbacks;
        Assert.Equal(["{\"n\":3}", "{\"side\":\"a2\"}"], stored.Select(row => row.Parameters));
        Assert.All(stored, row => Assert.Equal(workspace.State.TurnNumber, row.SubscribedTurn));

        Assert.Equal(0, ReplyStorage.ApplyCallbacks(workspace, []));
        Assert.Empty(fixture.MemoryIn(workspace).Callbacks);
    }
}
