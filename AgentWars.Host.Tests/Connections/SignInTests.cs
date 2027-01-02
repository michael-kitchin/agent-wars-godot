using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Connections;

/// <summary>Checks the sign-in between the real client and the real gate, over a real encrypted connection on this computer.</summary>
/// <remarks>
/// <para>Purpose: Proves that only a connection that proves the password or the token, and has the right version and map, reaches the game's messages, and that each refusal says its own reason.</para>
/// <para>When to use: Runs with the host tests. The gate's clock is manual, so no test waits for a real second.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SignInTests
{
    /// <summary>A password that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: An invented value, never a real password.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A usable password.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Password = "correct horse battery staple";

    /// <summary>Closes what a sign-in left open.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a test from leaving a connection open.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: Both ends are closed.</para>
    /// </remarks>
    /// <param name="admission">What the gate admitted, or null.</param>
    /// <param name="result">What the client came to.</param>
    private static async Task CloseAsync(GateAdmission? admission, SignInResult result)
    {
        if (admission is not null)
        {
            await admission.Transport.DisposeAsync();
        }

        if (result.Transport is not null)
        {
            await result.Transport.DisposeAsync();
        }
    }

    /// <summary>A host with no password lets a new player in, and the transport then carries game messages.</summary>
    [Fact]
    public async Task APlayerSignsInToAHostWithNoPassword()
    {
        await using var rig = new SignInRig();

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(SignInAttempt.Plain("Halyard"));

        Assert.Equal(SignInOutcome.SignedIn, result.Outcome);
        Assert.NotNull(admission);
        Assert.Equal(admission.PlayerId, result.Welcome!.PlayerId);
        Assert.Null(result.Welcome.HostProof);
        Assert.Equal(SignInStage.Match, result.Welcome.Stage);
        Assert.Equal("Halyard", Assert.Single(rig.Register.Players()).Name);
        await result.Transport!.SendAsync(new UnreadyRequest(1), TestContext.Current.CancellationToken);
        Assert.IsType<UnreadyRequest>(await admission.Transport.ReceiveAsync(TestContext.Current.CancellationToken));
        await CloseAsync(admission, result);
    }

    /// <summary>The right password lets a player in, and the host's proof of it is checked by the client.</summary>
    [Fact]
    public async Task TheRightPasswordSignsIn()
    {
        await using var rig = new SignInRig(Password);

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null));

        Assert.Equal(SignInOutcome.SignedIn, result.Outcome);
        Assert.NotNull(result.Welcome!.HostProof);
        Assert.Equal(SignInProof.Bytes, result.Welcome.HostProof!.Length);
        await CloseAsync(admission, result);
    }

    /// <summary>A wrong password is refused with its own sentence, and nothing is added to the register.</summary>
    [Fact]
    public async Task AWrongPasswordIsRefused()
    {
        await using var rig = new SignInRig(Password);

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(new SignInAttempt("Halyard", "not the password", [], null));

        Assert.Null(admission);
        Assert.Equal(SignInOutcome.Refused, result.Outcome);
        Assert.Equal(RefusalReason.WrongPassword, result.Refusal!.Reason);
        Assert.Equal("The password is wrong.", result.Message);
        Assert.Empty(rig.Register.Players());
    }

    /// <summary>A missing password is refused the same way.</summary>
    [Fact]
    public async Task AMissingPasswordIsRefused()
    {
        await using var rig = new SignInRig(Password);

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(SignInAttempt.Plain("Halyard"));

        Assert.Null(admission);
        Assert.Equal(RefusalReason.WrongPassword, result.Refusal!.Reason);
    }

    /// <summary>A password that the host does not need stops the client before anything is sent.</summary>
    [Fact]
    public async Task AUnneededPasswordStopsTheClientAndSendsNothing()
    {
        await using var rig = new SignInRig();
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();

        SignInResult result = await SignInClient.RunAsync(client, new SignInAttempt("Halyard", Password, [], null), TimeProvider.System, TestContext.Current.CancellationToken);

        Assert.Equal(SignInOutcome.PasswordNotUsed, result.Outcome);
        Assert.Equal("This host uses no password. Clear the password to join it anyway.", result.Message);
        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        Assert.Empty(rig.Register.Players());
    }

    /// <summary>A host that gets a proof of a password that it does not use refuses it, and does not answer with a proof of its own.</summary>
    [Fact]
    public async Task AHostWithNoPasswordRefusesAPasswordProof()
    {
        await using var rig = new SignInRig();
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        await client.ReceiveAsync(TestContext.Current.CancellationToken);

        await client.SendAsync(SignInRequestOf("Halyard", new byte[32], passwordProof: new byte[32]), TestContext.Current.CancellationToken);

        Refused refused = Assert.IsType<Refused>(await client.ReceiveAsync(TestContext.Current.CancellationToken));
        Assert.Equal(RefusalReason.NoPasswordNeeded, refused.Reason);
        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        await client.DisposeAsync();
    }

    /// <summary>A client of another version is refused with a sentence that names both versions.</summary>
    [Fact]
    public async Task AnotherVersionIsRefusedAndBothVersionsAreNamed()
    {
        await using var rig = new SignInRig();
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        await client.ReceiveAsync(TestContext.Current.CancellationToken);

        await client.SendAsync(SignInRequestOf("Halyard", new byte[32], version: "9.9.9"), TestContext.Current.CancellationToken);

        Refused refused = Assert.IsType<Refused>(await client.ReceiveAsync(TestContext.Current.CancellationToken));
        string text = RefusalTexts.For(refused, SignInProtocol.Number, "9.9.9");
        Assert.Equal(RefusalReason.OtherVersion, refused.Reason);
        Assert.Contains(SignInProtocol.GameVersion, text, StringComparison.Ordinal);
        Assert.Contains("9.9.9", text, StringComparison.Ordinal);
        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        await client.DisposeAsync();
    }

    /// <summary>A client of the preview's protocol number is refused, even with the same game version.</summary>
    [Fact]
    public async Task AClientOfProtocolSixIsRefusedWithTheSameVersion()
    {
        await using var rig = new SignInRig();
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        await client.ReceiveAsync(TestContext.Current.CancellationToken);

        await client.SendAsync(SignInRequestOf("Halyard", new byte[32]) with { ProtocolNumber = 6 }, TestContext.Current.CancellationToken);

        Refused refused = Assert.IsType<Refused>(await client.ReceiveAsync(TestContext.Current.CancellationToken));
        Assert.Equal(RefusalReason.OtherVersion, refused.Reason);
        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        await client.DisposeAsync();
    }

    /// <summary>A client without the host's map is refused with the map named, and only after the password was right.</summary>
    [Fact]
    public async Task AMissingMapIsRefusedAfterThePassword()
    {
        await using var rig = new SignInRig(Password, "western_europe");

        (GateAdmission? wrongPassword, SignInResult first) = await rig.SignInAsync(new SignInAttempt("Halyard", "wrong", ["global"], null));
        (GateAdmission? rightPassword, SignInResult second) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, ["global"], null));
        (GateAdmission? withMap, SignInResult third) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, ["global", "western_europe"], null));

        Assert.Equal(RefusalReason.WrongPassword, first.Refusal!.Reason);
        Assert.Equal(RefusalReason.MissingMap, second.Refusal!.Reason);
        Assert.Equal("western_europe", second.Refusal.Detail);
        Assert.Contains("western_europe", second.Message, StringComparison.Ordinal);
        Assert.Null(wrongPassword);
        Assert.Null(rightPassword);
        Assert.Equal(SignInOutcome.SignedIn, third.Outcome);
        await CloseAsync(withMap, third);
    }

    /// <summary>A list of map IDs is cut at the limit and keeps only known maps, so a long list of nonsense cannot hide the missing map.</summary>
    [Fact]
    public async Task AListOfMapsIsBoundedAndFiltered()
    {
        await using var rig = new SignInRig(mapId: "western_europe");
        string[] nonsense = [.. Enumerable.Range(0, 200).Select(number => $"made_up_{number}")];

        (GateAdmission? hidden, SignInResult first) = await rig.SignInAsync(new SignInAttempt("Halyard", null, [.. nonsense, "western_europe"], null));
        (GateAdmission? listed, SignInResult second) = await rig.SignInAsync(new SignInAttempt("Halyard", null, ["western_europe"], null));

        Assert.Equal(RefusalReason.MissingMap, first.Refusal!.Reason);
        Assert.Null(hidden);
        Assert.Equal(SignInOutcome.SignedIn, second.Outcome);
        await CloseAsync(listed, second);
    }

    /// <summary>A name is cleaned, and an empty one becomes Player.</summary>
    [Fact]
    public async Task ANameIsCleanedAndAnEmptyOneBecomesPlayer()
    {
        await using var rig = new SignInRig();

        (GateAdmission? first, SignInResult one) = await rig.SignInAsync(SignInAttempt.Plain("   "));
        (GateAdmission? second, SignInResult two) = await rig.SignInAsync(SignInAttempt.Plain("A very long name that goes past the limit"));

        Assert.Equal(["Player", "A very long name"], rig.Register.Players().Select(player => player.Name));
        await CloseAsync(first, one);
        await CloseAsync(second, two);
    }

    /// <summary>A token signs a player in without the password, and the host proves the token back.</summary>
    [Fact]
    public async Task ATokenSignsInWithoutThePasswordAndTheHostProvesItBack()
    {
        await using var rig = new SignInRig(Password);
        SignInAttempt rejoin = rig.Rejoining("Halyard");

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(rejoin);

        Assert.Equal(SignInOutcome.SignedIn, result.Outcome);
        Assert.Equal(rejoin.Rejoin!.PlayerId, admission!.PlayerId);
        Assert.NotNull(result.Welcome!.HostProof);
        await CloseAsync(admission, result);
    }

    /// <summary>A wrong token proof is refused as a seat that is no longer kept, and counts as a failure.</summary>
    [Fact]
    public async Task AWrongTokenProofIsRefused()
    {
        await using var rig = new SignInRig();
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        SignInAttempt wrong = rejoin with { Rejoin = rejoin.Rejoin! with { Token = new byte[32] } };

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(wrong);

        Assert.Null(admission);
        Assert.Equal(RefusalReason.SeatNotKept, result.Refusal!.Reason);
        Assert.Equal("Your seat is no longer kept for you.", result.Message);
    }

    /// <summary>A token of another run keeps its entry, sends no proof, and offers to join as a new player.</summary>
    [Fact]
    public async Task ATokenOfAnotherRunSendsNothing()
    {
        await using var rig = new SignInRig();
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        SignInAttempt other = rejoin with { Rejoin = rejoin.Rejoin! with { RunId = new byte[16] } };
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();

        SignInResult result = await SignInClient.RunAsync(client, other, TimeProvider.System, TestContext.Current.CancellationToken);

        Assert.Equal(SignInOutcome.OtherRun, result.Outcome);
        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
    }

    /// <summary>A client that goes away before it says anything is refused quietly and leaves nothing in the register.</summary>
    [Fact]
    public async Task AClientThatGoesAwayBeforeItSpeaksIsForgotten()
    {
        await using var rig = new SignInRig();
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        // A client that goes away before it says anything ends the gate's wait.
        await client.DisposeAsync();

        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        Assert.Empty(rig.Register.Players());
    }

    /// <summary>Builds a sign-in request with the current versions, for tests that play the client by hand.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the one field that it changes.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: A request that differs from a good one only in the given fields.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="nonce">The nonce.</param>
    /// <param name="version">The game version.</param>
    /// <param name="passwordProof">A password proof, or null.</param>
    private static SignInRequest SignInRequestOf(string name, byte[] nonce, string? version = null, byte[]? passwordProof = null) =>
        new(SignInProtocol.Number, version ?? SignInProtocol.GameVersion, name, nonce, [], passwordProof, null, null);
}
