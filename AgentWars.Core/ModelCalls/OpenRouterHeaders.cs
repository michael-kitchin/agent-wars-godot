using System.Net.Http.Headers;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The headers of OpenRouter requests.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openRouterAttributionHeaders.ts</c>: the key, and the public app names that OpenRouter shows for attribution.</para>
/// <para>When to use: When building a chat request or a model list request.</para>
/// <para>Expected outcome: The same header names and values as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpenRouterHeaders
{
    /// <summary>The page that identifies the app. A public name, as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: OpenRouter groups requests by this address.</para>
    /// <para>When to use: In every request.</para>
    /// <para>Expected outcome: Holds nothing about the player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Referer = "https://github.com/michael-kitchin/agent-wars";

    /// <summary>The app title that OpenRouter shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the app in OpenRouter's lists.</para>
    /// <para>When to use: In every request.</para>
    /// <para>Expected outcome: Same as the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Title = "Agent Wars";

    /// <summary>The category that OpenRouter lists the app under.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the app in the right list.</para>
    /// <para>When to use: In every request.</para>
    /// <para>Expected outcome: Same as the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Categories = "game";

    /// <summary>The encodings that the client accepts and decodes itself.</summary>
    /// <remarks>
    /// <para>Purpose: Names only encodings that <see cref="ChatAttempt"/> can decode.</para>
    /// <para>When to use: In chat requests.</para>
    /// <para>Expected outcome: Same as the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AcceptEncoding = "gzip, deflate, br, identity";

    /// <summary>Gives the headers of a chat request.</summary>
    /// <remarks>
    /// <para>Purpose: One place that names the six headers.</para>
    /// <para>When to use: When a chat request is built.</para>
    /// <para>Expected outcome: Content type, bearer key, accepted encodings and the three app names, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key to send.</param>
    public static IReadOnlyList<KeyValuePair<string, string>> Chat(ApiKey key)
    {
        GameLog.Trace("Building chat headers");
        return
        [
            new("Content-Type", "application/json"),
            new("Authorization", "Bearer " + key.Value),
            new("Accept-Encoding", AcceptEncoding),
            .. Attribution(),
        ];
    }

    /// <summary>Gives the headers of a model list request.</summary>
    /// <remarks>
    /// <para>Purpose: A list request sends only the key and the app names.</para>
    /// <para>When to use: When a model list request is built.</para>
    /// <para>Expected outcome: The bearer key and the three app names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key to send.</param>
    public static IReadOnlyList<KeyValuePair<string, string>> Models(ApiKey key)
    {
        GameLog.Trace("Building model list headers");
        return [new("Authorization", "Bearer " + key.Value), .. Attribution()];
    }

    /// <summary>Builds a POST request with these headers and a JSON body.</summary>
    /// <remarks>
    /// <para>Purpose: The body is a <see cref="ByteArrayContent"/>, because <c>StringContent</c> adds a character set to the content type.</para>
    /// <para>When to use: By the chat attempt, for every send.</para>
    /// <para>Expected outcome: A request ready to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The chat address.</param>
    /// <param name="key">The key to send.</param>
    /// <param name="body">The UTF-8 JSON body.</param>
    public static HttpRequestMessage ChatRequest(Uri address, ApiKey key, byte[] body)
    {
        GameLog.Trace("Building a chat request of {0} bytes", body.Length);
        var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = new ByteArrayContent(body),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        foreach (KeyValuePair<string, string> header in Chat(key).Where(h => h.Key != "Content-Type"))
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return request;
    }

    /// <summary>Builds a GET request for the model list.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the client so the list request has the right headers.</para>
    /// <para>When to use: When listing models.</para>
    /// <para>Expected outcome: A request ready to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The model list address.</param>
    /// <param name="key">The key to send.</param>
    public static HttpRequestMessage ModelsRequest(Uri address, ApiKey key)
    {
        GameLog.Trace("Building a model list request");
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        foreach (KeyValuePair<string, string> header in Models(key))
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return request;
    }

    /// <summary>The three app names.</summary>
    /// <remarks>
    /// <para>Purpose: Chat and list requests share them.</para>
    /// <para>When to use: By <see cref="Chat"/> and <see cref="Models"/>.</para>
    /// <para>Expected outcome: Three headers, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static KeyValuePair<string, string>[] Attribution() =>
    [
        new("HTTP-Referer", Referer),
        new("X-OpenRouter-Title", Title),
        new("X-OpenRouter-Categories", Categories),
    ];
}
