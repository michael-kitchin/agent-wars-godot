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
    private static ImmutableArray<MemoryUpdate> Writes(params (string Key, string Tier)[] rows) => [.. rows.Select(row => new MemoryUpdate(true, row.Key, "text", row.Tier))];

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

    [Fact]
    public void ABattleAndADisabledGroupApplyNothingWithOneReason()
    {
        ConsultWorkspace workspace = ReplyFixture.Create().Workspace();

        Assert.Equal(["memoryUpdates dropped: not accepted in battle"], ReplyStorage.ApplyMemory(workspace, Writes(("a", "stored")), true, true).Drops);
        Assert.Equal(["memoryUpdates dropped: memory tool group is disabled."], ReplyStorage.ApplyMemory(workspace, Writes(("a", "stored")), false, false).Drops);
        Assert.Empty(ReplyStorage.ApplyMemory(workspace, [], true, false).Drops);
    }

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
