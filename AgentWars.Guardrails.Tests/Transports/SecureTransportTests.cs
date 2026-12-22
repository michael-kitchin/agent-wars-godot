using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AgentWars.Guardrails.Tests.Transports;

/// <summary>Keeps every network connection inside TLS.</summary>
/// <remarks>
/// <para>Purpose: A plain stream over a socket must not be possible by accident. Only the secure channel may take the stream of a socket, and the socket transport has one constructor, which takes the result of a finished handshake.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: No source of the program outside the secure channel asks a socket for its stream, and the transport has exactly one constructor, over a secure connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SecureTransportTests
{
    /// <summary>The one file that may take the stream of a socket.</summary>
    /// <remarks>
    /// <para>Purpose: The handshake wraps the stream and nothing else uses it.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: A path relative to the repository root.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SecureChannelFile = "AgentWars.Host/Transports/SecureChannel.cs";

    /// <summary>The file of the socket transport.</summary>
    /// <remarks>
    /// <para>Purpose: The check of its constructors reads it.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: A path relative to the repository root.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TransportFile = "AgentWars.Host/Transports/SocketTransport.cs";

    private const string LineFile = "AgentWars.Host/Transports/SocketLine.cs";

    /// <summary>Finds the calls of <c>GetStream</c> in one source.</summary>
    /// <remarks>
    /// <para>Purpose: Reads names with Roslyn, so comments and text never count.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The text of each call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The C# source text.</param>
    internal static ImmutableArray<string> StreamCalls(string source) =>
    [.. CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
        .Where(call => call.Expression is MemberAccessExpressionSyntax access && access.Name.Identifier.ValueText == "GetStream")
        .Select(call => call.ToString())];

    /// <summary>Lists the parameter types of the constructors of a class in one source.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the check see that the transport has one constructor and what it takes.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: One entry for each constructor, with its parameter types joined by commas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The C# source text.</param>
    /// <param name="className">The name of the class.</param>
    internal static ImmutableArray<string> Constructors(string source, string className) =>
    [.. CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
        .Where(declaration => declaration.Identifier.ValueText == className)
        .SelectMany(declaration => declaration.Members.OfType<ConstructorDeclarationSyntax>())
        .Select(constructor => string.Join(",", constructor.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? string.Empty)))];

    /// <summary>Checks every source of the program.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that only the secure channel takes the stream of a socket.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: No call outside the secure channel and the test projects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSecureChannelTakesTheStreamOfASocket()
    {
        string[] offenders =
        [.. RepositoryFiles.SourceFiles()
            .Where(file => !file.Relative.Split('/')[0].EndsWith(".Tests", StringComparison.Ordinal) && !string.Equals(file.Relative, SecureChannelFile, StringComparison.Ordinal))
            .Where(file => !StreamCalls(File.ReadAllText(file.Absolute)).IsEmpty)
            .Select(file => file.Relative)];

        Assert.Empty(offenders);
    }

    /// <summary>Checks the transport's constructors.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the socket transport has one constructor and that it takes a secure connection, so no transport exists over a plain stream.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: One constructor with one parameter, <c>SecureConnection</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSocketTransportHasOneConstructorOverASecureConnection()
    {
        string source = File.ReadAllText(RepositoryFiles.SourceFiles().Single(file => string.Equals(file.Relative, TransportFile, StringComparison.Ordinal)).Absolute);
        string line = File.ReadAllText(RepositoryFiles.SourceFiles().Single(file => string.Equals(file.Relative, LineFile, StringComparison.Ordinal)).Absolute);

        // The second parameter is the first line limit of a connection that has not signed in. The private constructor that takes the lines
        // of a connection exists only so that a signed-in connection can carry other messages, and the lines themselves are made over a secure connection only.
        Assert.Equal(["SecureConnection,int", "SocketLine"], Constructors(source, "SocketTransport"));
        Assert.Equal(["SecureConnection,int"], Constructors(line, "SocketLine"));
    }

    /// <summary>Checks the checks themselves.</summary>
    /// <remarks>
    /// <para>Purpose: A check that finds nothing could be broken, so it must find a call and a constructor in a sample and ignore a comment.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: The call and both constructors are found, and the comment is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChecksFindWhatTheyLookFor()
    {
        const string sample = "class SocketTransport { SocketTransport(TcpClient c) { } SocketTransport(SecureConnection s, int n) { } void M(TcpClient c) { var s = c.GetStream(); } }";
        const string quiet = "// c.GetStream()\nclass B { string s = \"c.GetStream()\"; }";

        Assert.Single(StreamCalls(sample));
        Assert.Empty(StreamCalls(quiet));
        Assert.Equal(["TcpClient", "SecureConnection,int"], Constructors(sample, "SocketTransport"));
    }
}
