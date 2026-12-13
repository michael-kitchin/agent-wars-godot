using System.Net;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Makes the one <see cref="HttpClient"/> that talks to OpenRouter.</summary>
/// <remarks>
/// <para>Purpose: Fixes the handler settings that keep seats apart and let the transport read raw bytes.</para>
/// <para>When to use: Once for each client.</para>
/// <para>Expected outcome: A client with no redirects, no cookies, no automatic decompression and an infinite timeout.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpenRouterHttp
{
    /// <summary>Creates the client.</summary>
    /// <remarks>
    /// <para>Purpose: Cookies are off, so one seat's session cannot reach another seat's request. Decompression is off, because the handler can hold back pieces that did arrive and the idle limit would then report a stall that did not happen. The attempt applies its own limits, so <see cref="HttpClient.Timeout"/> is infinite.</para>
    /// <para>When to use: Once, by the OpenRouter client.</para>
    /// <para>Expected outcome: A new client that the caller disposes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HttpClient CreateClient()
    {
        GameLog.Debug("Creating the OpenRouter HTTP client");
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.None,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };
        return new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }
}
