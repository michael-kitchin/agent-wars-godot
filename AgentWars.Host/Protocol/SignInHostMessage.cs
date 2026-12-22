using System.Text.Json.Serialization;

namespace AgentWars.Host.Protocol;

/// <summary>A message that a host may send before a client has signed in.</summary>
/// <remarks>
/// <para>Purpose: Is a family of its own, apart from <see cref="HostMessage"/>, so that nothing about a match can reach a connection that has not signed in.</para>
/// <para>When to use: Sent by the host's gate: the greeting first, then a welcome or a refusal.</para>
/// <para>Expected outcome: Three kinds, <see cref="Greeting"/>, <see cref="Welcome"/> and <see cref="Refused"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Greeting), "greeting")]
[JsonDerivedType(typeof(Welcome), "welcome")]
[JsonDerivedType(typeof(Refused), "refused")]
public abstract record SignInHostMessage;
