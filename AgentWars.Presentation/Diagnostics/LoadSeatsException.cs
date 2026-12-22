namespace AgentWars.Presentation.Diagnostics;

/// <summary>A saved match is refused because its seat lists leave more than one human seat.</summary>
/// <remarks>
/// <para>Purpose: Carries the sentence that names the seats, from the check before the map is loaded to the loading screen.</para>
/// <para>When to use: Thrown by the client's load when <c>SoloLoadSeats.Refusal</c> gives a sentence.</para>
/// <para>Expected outcome: <see cref="Sentence"/> is the message and holds no path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadSeatsException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="LoadSeatsException"/> class.</summary>
    public LoadSeatsException()
        : this(FailureTexts.MoreThanOnePlayer)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LoadSeatsException"/> class.</summary>
    /// <param name="sentence">The sentence to show.</param>
    public LoadSeatsException(string sentence)
        : base(sentence)
    {
        Sentence = sentence;
    }

    /// <summary>Initializes a new instance of the <see cref="LoadSeatsException"/> class.</summary>
    /// <param name="sentence">The sentence to show.</param>
    /// <param name="innerException">The cause.</param>
    public LoadSeatsException(string sentence, Exception innerException)
        : base(sentence, innerException)
    {
        Sentence = sentence;
    }

    /// <summary>Gets the sentence to show on the loading screen.</summary>
    public string Sentence { get; }
}
