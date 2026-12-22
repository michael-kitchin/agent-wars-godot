using System.Text.Json.Serialization;

namespace AgentWars.Host.Protocol;

/// <summary>A message that a client may send before it has signed in.</summary>
/// <remarks>
/// <para>Purpose: Is a family of its own, apart from <see cref="ClientMessage"/>, so that a connection that has not proved the password and the version cannot even name a game request. The decoder of a connection that has not signed in knows only this family.</para>
/// <para>When to use: Sent as the first and only message of a client's side of the sign-in.</para>
/// <para>Expected outcome: One kind, <see cref="SignInRequest"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SignInRequest), "signIn")]
public abstract record SignInClientMessage;
