namespace AgentWars.Presentation.Tooltips;

/// <summary>Decides when a tip shows and hides.</summary>
/// <remarks>
/// <para>Purpose: Ports Electron's two rules. A control tip shows <see cref="DelayMilliseconds"/> after the pointer arrives on the control, and moving on the same control does not start the wait again. A hex tip shows after the same time at rest: moving more than <see cref="RestPixels"/> before it opens starts the wait again. An open tip follows the pointer, and another target starts the wait again. A press, a key, the wheel, a loss of focus and a target that goes away hide it. After a press, the control's tip stays away until the pointer leaves it.</para>
/// <para>When to use: One for each kind of tip. Feed it the pointer, events and elapsed time, and read <see cref="IsVisible"/>.</para>
/// <para>Expected outcome: A state that needs no clock, so a test passes the milliseconds in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TipTiming
{
    /// <summary>How long a tip waits before it shows.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>HEX_DETAILS_TOOLTIP_DELAY_MS</c>.</para>
    /// <para>When to use: By <see cref="TipTiming"/>.</para>
    /// <para>Expected outcome: 1,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DelayMilliseconds = 1000;

    /// <summary>How far a hex tip's pointer may move before the wait starts again.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's rest rule.</para>
    /// <para>When to use: By <see cref="TipTiming"/>.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RestPixels = 6;

    /// <summary>Whether this timer is for control tips or hex tips.</summary>
    private readonly TipKind _kind;
    /// <summary>What the pointer is on.</summary>
    private object? _target;
    /// <summary>The milliseconds waited so far.</summary>
    private int _waited;
    /// <summary>Whether a press keeps the tip away until the pointer leaves.</summary>
    private bool _suppressed;
    /// <summary>Whether something blocks tips now.</summary>
    private bool _blocked;
    /// <summary>Whether the wait is over.</summary>
    private bool _expired;
    /// <summary>The pointer's x when the wait began.</summary>
    private double _anchorX;
    /// <summary>The pointer's y when the wait began.</summary>
    private double _anchorY;

    /// <summary>Makes a timer.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the rule.</para>
    /// <para>When to use: Once for each kind of tip.</para>
    /// <para>Expected outcome: A timer with nothing under the pointer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The rule to follow.</param>
    public TipTiming(TipKind kind) => _kind = kind;

    /// <summary>Whether the tip shows.</summary>
    /// <remarks>
    /// <para>Purpose: The screen reads it after each change.</para>
    /// <para>When to use: After <see cref="Advance"/> and each event.</para>
    /// <para>Expected outcome: True while a tip is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsVisible { get; private set; }

    /// <summary>The target under the pointer or focus, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which control or hex the tip belongs to.</para>
    /// <para>When to use: When the tip opens.</para>
    /// <para>Expected outcome: The object last given to <see cref="PointerMoved"/> or <see cref="Focus"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public object? Target => _target;

    /// <summary>The pointer's last horizontal position.</summary>
    /// <remarks>
    /// <para>Purpose: A visible tip follows it.</para>
    /// <para>When to use: When placing the tip.</para>
    /// <para>Expected outcome: Pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double X { get; private set; }

    /// <summary>The pointer's last vertical position.</summary>
    /// <remarks>
    /// <para>Purpose: A visible tip follows it.</para>
    /// <para>When to use: When placing the tip.</para>
    /// <para>Expected outcome: Pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Y { get; private set; }

    /// <summary>Whether the tip came from keyboard focus and sits at the control.</summary>
    /// <remarks>
    /// <para>Purpose: Placement uses the control's corner instead of the pointer.</para>
    /// <para>When to use: When placing the tip.</para>
    /// <para>Expected outcome: True after <see cref="Focus"/>, false after a pointer move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FromKeyboard { get; private set; }

    /// <summary>Whether another, more urgent tip covers this one.</summary>
    /// <remarks>
    /// <para>Purpose: While a tip about a blocked or risky order shows, this one hides and stays away. When the block ends, the wait starts again.</para>
    /// <para>When to use: Set each frame by the screen.</para>
    /// <para>Expected outcome: A true value hides the tip and stops the wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Blocked
    {
        get => _blocked;
        set
        {
            if (_blocked == value)
            {
                return;
            }

            _blocked = value;
            _waited = 0;
            if (value)
            {
                IsVisible = false;
            }
        }
    }

    /// <summary>Tells where the pointer is.</summary>
    /// <remarks>
    /// <para>Purpose: A new target hides the tip and starts the wait. The same target follows the pointer, and a hex target that moves too far before it opens starts again.</para>
    /// <para>When to use: Each time the pointer moves or the target under it may have changed.</para>
    /// <para>Expected outcome: The state follows the rules of the class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The control or hex under the pointer, or null.</param>
    /// <param name="x">The pointer's horizontal position.</param>
    /// <param name="y">The pointer's vertical position.</param>
    public void PointerMoved(object? target, double x, double y)
    {
        if (target is null)
        {
            Clear();
            return;
        }

        bool moved = x != X || y != Y;
        X = x;
        Y = y;
        if (!ReferenceEquals(target, _target) && !Equals(target, _target))
        {
            _target = target;
            IsVisible = false;
            _suppressed = false;
            _expired = false;
            _waited = 0;
            _anchorX = x;
            _anchorY = y;
            FromKeyboard = false;
            return;
        }

        FromKeyboard = false;
        if (_expired && moved)
        {
            _expired = false;
            _waited = 0;
            _anchorX = x;
            _anchorY = y;
        }

        if (_kind == TipKind.Hex && !IsVisible && Math.Max(Math.Abs(x - _anchorX), Math.Abs(y - _anchorY)) > RestPixels)
        {
            _waited = 0;
            _anchorX = x;
            _anchorY = y;
        }
    }

    /// <summary>Tells that keyboard focus arrived on a control.</summary>
    /// <remarks>
    /// <para>Purpose: A focused control shows its tip at its own corner after the same wait.</para>
    /// <para>When to use: When focus changes to a control that has a tip.</para>
    /// <para>Expected outcome: The control is the target and the wait starts, unless it already was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The control.</param>
    public void Focus(object target)
    {
        if (Equals(target, _target))
        {
            return;
        }

        _target = target;
        IsVisible = false;
        _suppressed = false;
        _waited = 0;
        FromKeyboard = true;
    }

    /// <summary>Sets where a keyboard tip sits.</summary>
    /// <remarks>
    /// <para>Purpose: The control may move, so the screen gives its corner each frame.</para>
    /// <para>When to use: While <see cref="FromKeyboard"/> is true.</para>
    /// <para>Expected outcome: <see cref="X"/> and <see cref="Y"/> change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The control's left edge.</param>
    /// <param name="y">The control's top edge.</param>
    public void Place(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Counts time toward the tip.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the tip once the wait is over, unless it is suppressed or blocked.</para>
    /// <para>When to use: Each frame, with the milliseconds since the last one.</para>
    /// <para>Expected outcome: <see cref="IsVisible"/> becomes true after <see cref="DelayMilliseconds"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsedMilliseconds">The time that has passed.</param>
    public void Advance(int elapsedMilliseconds)
    {
        if (_target is null || IsVisible || _suppressed || _blocked || _expired)
        {
            return;
        }

        _waited += Math.Max(0, elapsedMilliseconds);
        if (_waited >= DelayMilliseconds)
        {
            IsVisible = true;
        }
    }

    /// <summary>Hides the tip after a press.</summary>
    /// <remarks>
    /// <para>Purpose: A press, or opening or choosing in a dropdown, keeps a control's tip away until the pointer leaves it. A hex tip starts its wait again.</para>
    /// <para>When to use: On a mouse button press.</para>
    /// <para>Expected outcome: The tip is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Press()
    {
        IsVisible = false;
        _waited = 0;
        _suppressed = _kind == TipKind.Control;
    }

    /// <summary>Hides a tip that goes away by itself, until the pointer moves.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's blocked tip hides a short time after the pointer stops, and shows again one wait after the pointer moves.</para>
    /// <para>When to use: When the pointer has not moved for the tip's time to live.</para>
    /// <para>Expected outcome: The tip is hidden and no wait runs until the pointer moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Expire()
    {
        IsVisible = false;
        _waited = 0;
        _expired = true;
    }

    /// <summary>Hides the tip after a key or the wheel.</summary>
    /// <remarks>
    /// <para>Purpose: The player is doing something else.</para>
    /// <para>When to use: On a key press or a wheel turn.</para>
    /// <para>Expected outcome: The tip is hidden and its wait starts again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Interrupt()
    {
        IsVisible = false;
        _waited = 0;
    }

    /// <summary>Forgets the target.</summary>
    /// <remarks>
    /// <para>Purpose: The pointer left, focus was lost or the control went away.</para>
    /// <para>When to use: On those events.</para>
    /// <para>Expected outcome: No target and no tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        _target = null;
        IsVisible = false;
        _suppressed = false;
        _waited = 0;
        FromKeyboard = false;
    }
}
