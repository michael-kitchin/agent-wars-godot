using AgentWars.Core.Logging;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Connections;

/// <summary>Checks what the gate does about a stranger who guesses, and about a host that is full.</summary>
/// <remarks>
/// <para>Purpose: Proves the pause after wrong passwords, its end on the clock, that a valid token is let in whatever the address or the number of players, that addresses of one IPv6 network count as one, and that nothing a stranger sends reaches the log.</para>
/// <para>When to use: Runs with the host tests, on a manual clock.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ConnectionGateLimitTests : IDisposable
{
    /// <summary>A password that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: An invented value, never a real password.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A usable password.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Password = "an invented long password";

    /// <summary>The lines that were logged.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the log.</para>
    /// <para>When to use: By the tests that read the log.</para>
    /// <para>Expected outcome: Every line since the sink was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _lines = new();

    /// <summary>Stops capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: The log is shared between tests.</para>
    /// <para>When to use: By the test framework.</para>
    /// <para>Expected outcome: The sink is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Five wrong passwords from one address block passwords from it, and a minute later it is free again.</summary>
    [Fact]
    public async Task FiveWrongPasswordsBlockAnAddressForAMinute()
    {
        await using var rig = new SignInRig(Password);
        SignInAttempt wrong = new("Halyard", "wrong password", [], null);

        for (int attempt = 0; attempt < SignInLimits.MaxFailures; attempt++)
        {
            (_, SignInResult result) = await rig.SignInAsync(wrong, "a");
            Assert.Equal(RefusalReason.WrongPassword, result.Refusal!.Reason);
        }

        (GateAdmission? blocked, SignInResult tooMany) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null), "a");
        (GateAdmission? other, SignInResult otherAddress) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null), "b");
        rig.Clock.Advance(SignInLimits.FailureWindow);
        (GateAdmission? later, SignInResult free) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null), "a");

        Assert.Null(blocked);
        Assert.Equal(RefusalReason.TooManyTries, tooMany.Refusal!.Reason);
        Assert.Equal(SignInOutcome.SignedIn, otherAddress.Outcome);
        Assert.Equal(SignInOutcome.SignedIn, free.Outcome);
        await other!.Transport.DisposeAsync();
        await later!.Transport.DisposeAsync();
    }

    /// <summary>A valid token is let in from an address that is blocked.</summary>
    [Fact]
    public async Task ATokenIsLetInFromABlockedAddress()
    {
        await using var rig = new SignInRig(Password);
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        for (int attempt = 0; attempt < SignInLimits.MaxFailures; attempt++)
        {
            await rig.SignInAsync(new SignInAttempt("Halyard", "wrong password", [], null), "shared");
        }

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(rejoin, "shared");

        Assert.Equal(SignInOutcome.SignedIn, result.Outcome);
        await admission!.Transport.DisposeAsync();
    }

    /// <summary>A new player is refused when twelve are connected, and a player with a token is still let in.</summary>
    [Fact]
    public async Task ATokenIsLetInOnAFullHost()
    {
        await using var rig = new SignInRig();
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        for (int player = 0; player < SignInLimits.MaxSignedIn; player++)
        {
            Assert.NotNull(rig.Register.TryAdd($"P{player}", SignInLimits.MaxSignedIn));
        }

        (GateAdmission? refused, SignInResult full) = await rig.SignInAsync(SignInAttempt.Plain("Late"));
        (GateAdmission? returning, SignInResult back) = await rig.SignInAsync(rejoin);

        Assert.Null(refused);
        Assert.Equal(RefusalReason.Full, full.Refusal!.Reason);
        Assert.Equal(SignInOutcome.SignedIn, back.Outcome);
        await returning!.Transport.DisposeAsync();
    }

    /// <summary>Two IPv6 addresses of one network are counted as one address.</summary>
    [Fact]
    public async Task TwoIpv6AddressesOfOneNetworkCountAsOne()
    {
        await using var rig = new SignInRig(Password);
        string first = AddressGroup.KeyOf(System.Net.IPAddress.Parse("2001:db8:1:2:aaaa::1"));
        string second = AddressGroup.KeyOf(System.Net.IPAddress.Parse("2001:db8:1:2:bbbb::9"));
        for (int attempt = 0; attempt < SignInLimits.MaxFailures; attempt++)
        {
            await rig.SignInAsync(new SignInAttempt("Halyard", "wrong password", [], null), first);
        }

        (GateAdmission? admission, SignInResult result) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null), second);

        Assert.Null(admission);
        Assert.Equal(RefusalReason.TooManyTries, result.Refusal!.Reason);
    }

    /// <summary>The ledger remembers at most 256 addresses and drops the oldest first.</summary>
    [Fact]
    public void TheLedgerRemembersAtMost256AddressesAndDropsTheOldest()
    {
        var clock = new Core.Tests.Support.ManualTimeProvider();
        var ledger = new FailureLedger(clock);
        for (int failure = 0; failure < SignInLimits.MaxFailures; failure++)
        {
            ledger.Record("first");
        }

        Assert.True(ledger.IsBlocked("first"));
        for (int address = 0; address < SignInLimits.MaxRememberedAddresses; address++)
        {
            ledger.Record($"address {address}");
        }

        Assert.Equal(SignInLimits.MaxRememberedAddresses, ledger.RememberedAddresses);
        Assert.False(ledger.IsBlocked("first"));
    }

    /// <summary>Failures older than the window no longer count.</summary>
    [Fact]
    public void FailuresOlderThanTheWindowDoNotCount()
    {
        var clock = new Core.Tests.Support.ManualTimeProvider();
        var ledger = new FailureLedger(clock);
        for (int failure = 0; failure < SignInLimits.MaxFailures - 1; failure++)
        {
            ledger.Record("a");
        }

        clock.Advance(SignInLimits.FailureWindow);
        ledger.Record("a");

        Assert.False(ledger.IsBlocked("a"));
    }

    /// <summary>The log of refused connections writes one line a minute for each reason, with the count, and holds no address.</summary>
    [Fact]
    public void RefusedConnectionsAreLoggedOnceAMinuteForEachReason()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        var clock = new Core.Tests.Support.ManualTimeProvider();
        var log = new RefusalLog(clock);

        for (int index = 0; index < 5; index++)
        {
            log.Record(RefusalReason.WrongPassword);
        }

        log.Record(RefusalReason.Full);
        Assert.Equal(2, _lines.Count);
        clock.Advance(SignInLimits.RefusalLogInterval);
        log.Record(RefusalReason.WrongPassword);

        Assert.Contains(_lines, line => line.Contains("5 connection(s) were refused", StringComparison.Ordinal));
        log.Flush();
        Assert.DoesNotContain(_lines, line => line.Contains("127.0.0.1", StringComparison.Ordinal));
    }

    /// <summary>A whole sign-in with a password and one with a token write no password, proof, token, nonce or address to the log.</summary>
    [Fact]
    public async Task NoSecretReachesTheLog()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        await using var rig = new SignInRig(Password);
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        byte[] token = rejoin.Rejoin!.Token;

        (GateAdmission? first, SignInResult one) = await rig.SignInAsync(new SignInAttempt("Halyard", Password, [], null), "203.0.113.9");
        (GateAdmission? second, SignInResult two) = await rig.SignInAsync(rejoin, "203.0.113.9");
        (_, SignInResult three) = await rig.SignInAsync(new SignInAttempt("Halyard", "another wrong password", [], null), "203.0.113.9");

        string everything = string.Join('\n', _lines);
        string[] secrets =
        [
            Password,
            "another wrong password",
            Convert.ToBase64String(token),
            Convert.ToHexString(token),
            Convert.ToBase64String(one.Welcome!.HostProof!),
            Convert.ToBase64String(two.Welcome!.HostProof!),
            Convert.ToBase64String(rig.Secrets.RunId),
            Convert.ToBase64String(rig.Secrets.Current.Key!.Bytes),
            Convert.ToBase64String(rig.Secrets.Current.Salt),
            "203.0.113.9",
            "127.0.0.1",
        ];
        Assert.All(secrets, secret => Assert.DoesNotContain(secret, everything, StringComparison.Ordinal));
        Assert.Equal(SignInOutcome.Refused, three.Outcome);
        await first!.Transport.DisposeAsync();
        await second!.Transport.DisposeAsync();
    }

    /// <summary>A sink that keeps lines.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the log.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: Keeps every line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Capture(System.Collections.Concurrent.ConcurrentQueue<string> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => lines.Enqueue(line);
    }
}
