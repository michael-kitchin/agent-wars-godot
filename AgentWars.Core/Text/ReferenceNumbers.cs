using System.Globalization;
using System.Numerics;
using System.Text;

namespace AgentWars.Core.Text;

/// <summary>Rounds, writes and reads numbers as JavaScript does.</summary>
/// <remarks>
/// <para>Purpose: <c>Math.round</c> rounds a half toward positive infinity, <c>toFixed</c> writes negative zero as <c>0</c>, and <c>String(number)</c> writes the shortest text that reads back as the same number, with no <c>.0</c>. <see cref="Math.Round(double)"/> and the default number format of .NET do none of these, and a prompt would differ by one character.</para>
/// <para>When to use: Wherever the reference calls <c>Math.round</c>, <c>toFixed</c> or <c>Number(text)</c>, or turns a number into text.</para>
/// <para>Expected outcome: The same number or text that Node 24 gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReferenceNumbers
{
    /// <summary>The size from which <c>toFixed</c> and <c>String</c> stop writing plain digits.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript writes 1e21 as <c>1e+21</c>.</para>
    /// <para>When to use: By <see cref="Fixed"/> and <see cref="ToText(double)"/>.</para>
    /// <para>Expected outcome: 1e21.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PlainLimit = 1e21;

    /// <summary>Rounds like <c>Math.round</c>.</summary>
    /// <remarks>
    /// <para>Purpose: A half rounds up, so 2.5 gives 3, -2.5 gives -2 and 0.5 gives 1. <c>Math.Round</c> rounds halves to even.</para>
    /// <para>When to use: In place of every <c>Math.round</c> of the reference.</para>
    /// <para>Expected outcome: The nearest whole number, with a half going toward positive infinity. NaN and infinities come back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    public static double Round(double value)
    {
        if (!double.IsFinite(value))
        {
            return value;
        }

        double floor = Math.Floor(value);
        return value - floor >= 0.5 ? floor + 1 : floor;
    }

    /// <summary>Writes a number with a fixed count of decimals like <c>toFixed</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The decimals of the exact value decide the rounding, and a half goes to the larger number, which is away from zero. Negative zero is written as zero, but a small negative number that rounds to zero keeps its minus sign, as in JavaScript.</para>
    /// <para>When to use: In place of every <c>toFixed</c> of the reference.</para>
    /// <para>Expected outcome: The text, in the invariant culture. From 1e21 on, the text of <see cref="ToText(double)"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the decimals are not from 0 to 100.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    /// <param name="decimals">The count of decimals.</param>
    public static string Fixed(double value, int decimals)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decimals, 100);
        if (!double.IsFinite(value) || Math.Abs(value) >= PlainLimit)
        {
            return ToText(value);
        }

        long bits = BitConverter.DoubleToInt64Bits(Math.Abs(value));
        int biased = (int)((bits >> 52) & 0x7FF);
        BigInteger mantissa = (bits & 0xFFFFFFFFFFFFFL) | (biased == 0 ? 0L : 1L << 52);
        int exponent = (biased == 0 ? 1 : biased) - 1075;
        BigInteger scaled = mantissa * BigInteger.Pow(10, decimals);
        BigInteger count;
        if (exponent >= 0)
        {
            count = scaled << exponent;
        }
        else
        {
            BigInteger divisor = BigInteger.One << -exponent;
            count = BigInteger.DivRem(scaled, divisor, out BigInteger remainder);
            count += remainder * 2 >= divisor ? BigInteger.One : BigInteger.Zero;
        }

        string digits = count.ToString(CultureInfo.InvariantCulture).PadLeft(decimals + 1, '0');
        string sign = value < 0 ? "-" : string.Empty;
        return decimals == 0 ? sign + digits : sign + digits[..^decimals] + "." + digits[^decimals..];
    }

    /// <summary>Writes a whole number as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same text as <c>String(number)</c>.</para>
    /// <para>When to use: When a count or a number is placed in a prompt.</para>
    /// <para>Expected outcome: Digits and a minus sign, in the invariant culture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    public static string ToText(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Writes a number as <c>String(number)</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: The shortest digits that read back as the same number, with no trailing <c>.0</c>, <c>0</c> for negative zero, plain digits from 1e-6 up to 1e21 and an exponent outside that range, as in <c>1e+21</c> and <c>1e-7</c>.</para>
    /// <para>When to use: When a number from a calculation is placed in a prompt, a tool answer or JSON.</para>
    /// <para>Expected outcome: The text. <c>NaN</c>, <c>Infinity</c> and <c>-Infinity</c> for the special values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    public static string ToText(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "Infinity" : "-Infinity";
        }

        if (value == 0)
        {
            return "0";
        }

        (string digits, int pointPlace) = Digits(Math.Abs(value));
        string sign = value < 0 ? "-" : string.Empty;
        int count = digits.Length;
        if (count <= pointPlace && pointPlace <= 21)
        {
            return sign + digits + new string('0', pointPlace - count);
        }

        if (0 < pointPlace && pointPlace <= 21)
        {
            return sign + digits[..pointPlace] + "." + digits[pointPlace..];
        }

        if (-6 < pointPlace && pointPlace <= 0)
        {
            return sign + "0." + new string('0', -pointPlace) + digits;
        }

        int exponent = pointPlace - 1;
        string exponentText = (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
        StringBuilder text = new(sign);
        text.Append(digits[0]);
        if (count > 1)
        {
            text.Append('.').Append(digits, 1, count - 1);
        }

        return text.Append('e').Append(exponentText).ToString();
    }

    /// <summary>Reads text as <c>Number(text)</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: A model may write a number as text. Besides decimal numbers, JavaScript accepts whole numbers in base 16, 8 and 2 with the prefixes <c>0x</c>, <c>0o</c> and <c>0b</c> and no sign.</para>
    /// <para>When to use: In place of every <c>Number(text)</c> of the reference.</para>
    /// <para>Expected outcome: Zero for blank text, the number, or NaN when the text is not one.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the text is null.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static double FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return 0;
        }

        int radix = trimmed.Length < 3 || trimmed[0] != '0' ? 10 : trimmed[1] switch
        {
            'x' or 'X' => 16,
            'o' or 'O' => 8,
            'b' or 'B' => 2,
            _ => 10,
        };
        if (radix == 10)
        {
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : double.NaN;
        }

        BigInteger whole = BigInteger.Zero;
        foreach (char character in trimmed.AsSpan(2))
        {
            int digit = char.IsAsciiHexDigit(character) ? Convert.ToInt32(character.ToString(), 16) : radix;
            if (digit >= radix)
            {
                return double.NaN;
            }

            whole = (whole * radix) + digit;
        }

        return (double)whole;
    }

    /// <summary>Splits a positive number into its shortest digits and the place of the decimal point.</summary>
    /// <remarks>
    /// <para>Purpose: .NET's round-trip text already holds the shortest digits. Only its layout differs.</para>
    /// <para>When to use: By <see cref="ToText(double)"/>.</para>
    /// <para>Expected outcome: The digits with no leading or trailing zero, and the count of digits before the point (the exponent plus one, in the terms of the language's rules).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">A positive finite number.</param>
    private static (string Digits, int PointPlace) Digits(double value)
    {
        string shortest = value.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = shortest.IndexOf('E', StringComparison.Ordinal);
        string mantissa = exponentAt >= 0 ? shortest[..exponentAt] : shortest;
        int exponent = exponentAt >= 0 ? int.Parse(shortest[(exponentAt + 1)..], CultureInfo.InvariantCulture) : 0;
        int dot = mantissa.IndexOf('.', StringComparison.Ordinal);
        string whole = dot >= 0 ? mantissa[..dot] : mantissa;
        string fraction = dot >= 0 ? mantissa[(dot + 1)..] : string.Empty;
        string all = whole + fraction;
        int leading = all.Length - all.TrimStart('0').Length;
        string digits = all.Trim('0');
        int pointPlace = whole.Length + exponent - leading;
        return (digits, pointPlace);
    }
}
