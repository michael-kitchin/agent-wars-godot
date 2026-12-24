using System.Globalization;
using AgentWars.Core.Network;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Network;

/// <summary>Works out the join screen.</summary>
/// <remarks>
/// <para>Purpose: Checks the fields, words the connecting stages and decides which buttons work, so that the screen holds no rule.</para>
/// <para>When to use: Each time a field or the connection's stage changes.</para>
/// <para>Expected outcome: A <see cref="JoinView"/>. The password is measured and never put in any text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class JoinModel
{
    /// <summary>The panel's title.</summary>
    public const string Title = "Join multiplayer";

    /// <summary>The longest password the protocol takes.</summary>
    public const int MaxPassword = 64;

    /// <summary>The note that joining needs no model key.</summary>
    public const string KeyNote = "The host's machine runs the game and every AI seat. Joining needs no OpenRouter key.";

    /// <summary>The label of the Join button.</summary>
    public const string JoinLabel = "Join lobby";

    /// <summary>The problem of an address that does not parse.</summary>
    public const string AddressProblem = "That is not an address. Use a name or an IP address, with an optional port, such as 192.168.1.20:47800.";

    /// <summary>Works out the view.</summary>
    /// <remarks>
    /// <para>Purpose: One place for every rule of the panel.</para>
    /// <para>When to use: Whenever the screen needs to draw.</para>
    /// <para>Expected outcome: The view for the given fields and stage. A field that is still empty has no problem but keeps Join disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The fields and the stage.</param>
    public static JoinView Of(JoinInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        bool editing = input.Phase == JoinPhase.Editing;
        bool hasAddress = !string.IsNullOrWhiteSpace(input.Address);
        bool addressOk = HostAddress.TryParse(input.Address, HostAddress.DefaultPort, out _);
        bool passwordOk = input.Password.Length <= MaxPassword;
        string? addressProblem = hasAddress && !addressOk ? AddressProblem : null;
        string? passwordProblem = passwordOk ? null : string.Create(CultureInfo.InvariantCulture, $"A password has 1 to {MaxPassword} characters. This one is too long.");
        (string? status, bool error) = StatusOf(input);
        return new JoinView
        {
            Title = Title,
            NameHint = string.Create(CultureInfo.InvariantCulture, $"Shown to the other players. Up to {Nicknames.MaxLength} characters."),
            AddressProblem = addressProblem,
            PasswordProblem = passwordProblem,
            KeyNote = KeyNote,
            Warning = input.Warning,
            Status = status,
            StatusIsError = error,
            CanJoin = editing && addressOk && passwordOk,
            JoinLabel = JoinLabel,
            FieldsEditable = editing,
            CanCancel = !editing,
        };
    }

    private static (string? Text, bool Error) StatusOf(JoinInput input) => input.Phase switch
    {
        JoinPhase.Connecting => ("Connecting…", false),
        JoinPhase.SigningIn => ("Signing in…", false),
        JoinPhase.Reconnecting => (string.Create(CultureInfo.InvariantCulture, $"Reconnecting, attempt {Math.Max(1, input.Attempt)}"), false),
        _ => (string.IsNullOrWhiteSpace(input.Refusal) ? null : input.Refusal, !string.IsNullOrWhiteSpace(input.Refusal)),
    };
}
