using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AgentWars.Presentation.Symbols;

/// <summary>Reads the unit symbols' SVG files into outlines.</summary>
/// <remarks>
/// <para>Purpose: The reference's six symbols use a small part of SVG: one <c>path</c> of the absolute commands <c>M L H V Q C Z</c>, or four rounded <c>rect</c> elements, two of them rotated. This reads exactly that, and refuses anything else, so a new file that needs more fails its test and never draws wrong.</para>
/// <para>When to use: By <see cref="UnitSymbols"/> and the tests.</para>
/// <para>Expected outcome: The contours of the file, with curves cut into short lines that stay within 0.05 file units of the curve.</para>
/// <para>Exceptions: <see cref="FormatException"/> for anything the reader does not support.</para>
/// </remarks>
public static partial class SymbolSvgReader
{
    /// <summary>How far a flattened curve may stray from the curve, in file units.</summary>
    public const double FlatnessTolerance = 0.05;

    /// <summary>The most lines that one curve is cut into.</summary>
    public const int MaxCurveSteps = 64;

    /// <summary>The number of lines that make a quarter circle of a rounded rectangle.</summary>
    public const int CornerSteps = 8;

    /// <summary>Matches one number of a path or a view box.</summary>
    [GeneratedRegex(@"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?")]
    private static partial Regex NumberPattern();

    /// <summary>Reads a symbol from the text of its file.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point.</para>
    /// <para>When to use: Once for each symbol and direction.</para>
    /// <para>Expected outcome: The outline.</para>
    /// <para>Exceptions: <see cref="FormatException"/>, naming the file and the piece, for an element, a command, a transform or a fill rule that is not supported.</para>
    /// </remarks>
    /// <param name="name">The symbol's name, used in messages.</param>
    /// <param name="svgText">The file's text.</param>
    public static SymbolOutline Read(string name, string svgText)
    {
        XElement root = XDocument.Parse(svgText).Root ?? throw new FormatException($"{name}: the file has no root element.");
        if (root.Name.LocalName != "svg")
        {
            throw new FormatException($"{name}: the root is {root.Name.LocalName}, not svg.");
        }

        double[] box = Numbers(name, (string?)root.Attribute("viewBox") ?? throw new FormatException($"{name}: no viewBox."));
        if (box.Length != 4 || box[2] <= 0 || box[3] <= 0)
        {
            throw new FormatException($"{name}: the viewBox is not four numbers with a size.");
        }

        var contours = ImmutableArray.CreateBuilder<ImmutableArray<(double X, double Y)>>();
        foreach (XElement element in root.Elements())
        {
            switch (element.Name.LocalName)
            {
                case "path":
                    CheckFillRule(name, element);
                    if (element.Attribute("transform") is not null)
                    {
                        throw new FormatException($"{name}: a transform on a path is not supported.");
                    }

                    contours.AddRange(PathContours(name, (string?)element.Attribute("d") ?? throw new FormatException($"{name}: a path has no d.")));
                    break;
                case "rect":
                    CheckFillRule(name, element);
                    contours.Add(Rectangle(name, element));
                    break;
                default:
                    throw new FormatException($"{name}: the element {element.Name.LocalName} is not supported.");
            }
        }

        return new SymbolOutline(name, (box[0], box[1], box[2], box[3]), contours.ToImmutable());
    }

    /// <summary>Refuses a fill rule other than nonzero.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SymbolRegion"/> fills by the nonzero rule only.</para>
    /// <para>When to use: For each shape.</para>
    /// <para>Expected outcome: Nothing, or an exception.</para>
    /// <para>Exceptions: <see cref="FormatException"/>.</para>
    /// </remarks>
    /// <param name="name">The file's name.</param>
    /// <param name="element">The shape.</param>
    private static void CheckFillRule(string name, XElement element)
    {
        string? rule = (string?)element.Attribute("fill-rule");
        if (rule is not null && rule != "nonzero")
        {
            throw new FormatException($"{name}: the fill rule {rule} is not supported.");
        }
    }

    /// <summary>Reads every number of a text.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers are read with the invariant culture.</para>
    /// <para>When to use: For a view box and a rotation.</para>
    /// <para>Expected outcome: The numbers in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The file's name.</param>
    /// <param name="text">The text.</param>
    private static double[] Numbers(string name, string text)
    {
        _ = name;
        return [.. NumberPattern().Matches(text).Select(match => double.Parse(match.Value, CultureInfo.InvariantCulture))];
    }

    /// <summary>Reads a path's data into contours.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the commands. A coordinate set that repeats after a command with no letter repeats it, except that the pairs after an <c>M</c>'s first pair are line points.</para>
    /// <para>When to use: For each <c>path</c>.</para>
    /// <para>Expected outcome: One closed contour for each subpath of at least three points.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a command other than <c>M L H V Q C Z</c> or a missing number.</para>
    /// </remarks>
    /// <param name="name">The file's name.</param>
    /// <param name="data">The path's <c>d</c> attribute.</param>
    private static List<ImmutableArray<(double X, double Y)>> PathContours(string name, string data)
    {
        var contours = new List<ImmutableArray<(double X, double Y)>>();
        List<(double X, double Y)> current = [];
        (double X, double Y) point = (0, 0);
        int position = 0;
        char command = ' ';

        void Close()
        {
            if (current.Count >= 3)
            {
                if (current[0] == current[^1])
                {
                    current.RemoveAt(current.Count - 1);
                }

                if (current.Count >= 3)
                {
                    contours.Add([.. current]);
                }
            }

            current = [];
        }

        while (true)
        {
            while (position < data.Length && (char.IsWhiteSpace(data[position]) || data[position] == ','))
            {
                position++;
            }

            if (position >= data.Length)
            {
                break;
            }

            if (char.IsLetter(data[position]))
            {
                command = data[position++];
                if ("MLHVQCZ".IndexOf(command, StringComparison.Ordinal) < 0)
                {
                    throw new FormatException($"{name}: the path command {command} is not supported.");
                }

                if (command == 'Z')
                {
                    Close();
                    continue;
                }
            }
            else if (command == ' ' || command == 'Z')
            {
                throw new FormatException($"{name}: a number with no command in the path.");
            }

            double Next()
            {
                while (position < data.Length && (char.IsWhiteSpace(data[position]) || data[position] == ','))
                {
                    position++;
                }

                Match match = NumberPattern().Match(data, position);
                if (!match.Success || match.Index != position)
                {
                    throw new FormatException($"{name}: a number is missing in the path near position {position}.");
                }

                position += match.Length;
                return double.Parse(match.Value, CultureInfo.InvariantCulture);
            }

            switch (command)
            {
                case 'M':
                    Close();
                    point = (Next(), Next());
                    current.Add(point);
                    command = 'L';
                    break;
                case 'L':
                    point = (Next(), Next());
                    current.Add(point);
                    break;
                case 'H':
                    point = (Next(), point.Y);
                    current.Add(point);
                    break;
                case 'V':
                    point = (point.X, Next());
                    current.Add(point);
                    break;
                case 'Q':
                {
                    (double, double) control = (Next(), Next());
                    (double, double) end = (Next(), Next());
                    AddQuadratic(current, point, control, end);
                    point = end;
                    break;
                }

                default:
                {
                    (double, double) first = (Next(), Next());
                    (double, double) second = (Next(), Next());
                    (double, double) end = (Next(), Next());
                    AddCubic(current, point, first, second, end);
                    point = end;
                    break;
                }
            }
        }

        Close();
        return contours;
    }

    /// <summary>Adds the points of a quadratic curve, after its start.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the curve into equal steps, as many as keep the chord's error under <see cref="FlatnessTolerance"/>, at most <see cref="MaxCurveSteps"/>.</para>
    /// <para>When to use: For a <c>Q</c> command.</para>
    /// <para>Expected outcome: The curve's points, ending at its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The contour so far.</param>
    /// <param name="start">The curve's start.</param>
    /// <param name="control">The control point.</param>
    /// <param name="end">The end.</param>
    private static void AddQuadratic(List<(double X, double Y)> points, (double X, double Y) start, (double X, double Y) control, (double X, double Y) end)
    {
        double bend = Math.Sqrt(Math.Pow(start.X - (2 * control.X) + end.X, 2) + Math.Pow(start.Y - (2 * control.Y) + end.Y, 2));
        int steps = StepsFor(bend / 4.0);
        for (int step = 1; step <= steps; step++)
        {
            double t = (double)step / steps;
            double u = 1 - t;
            points.Add(((u * u * start.X) + (2 * u * t * control.X) + (t * t * end.X), (u * u * start.Y) + (2 * u * t * control.Y) + (t * t * end.Y)));
        }
    }

    /// <summary>Adds the points of a cubic curve, after its start.</summary>
    /// <remarks>
    /// <para>Purpose: As <see cref="AddQuadratic"/>, for a <c>C</c> command.</para>
    /// <para>When to use: For a <c>C</c> command.</para>
    /// <para>Expected outcome: The curve's points, ending at its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The contour so far.</param>
    /// <param name="start">The curve's start.</param>
    /// <param name="first">The first control point.</param>
    /// <param name="second">The second control point.</param>
    /// <param name="end">The end.</param>
    private static void AddCubic(List<(double X, double Y)> points, (double X, double Y) start, (double X, double Y) first, (double X, double Y) second, (double X, double Y) end)
    {
        double bendA = Math.Sqrt(Math.Pow(start.X - (2 * first.X) + second.X, 2) + Math.Pow(start.Y - (2 * first.Y) + second.Y, 2));
        double bendB = Math.Sqrt(Math.Pow(first.X - (2 * second.X) + end.X, 2) + Math.Pow(first.Y - (2 * second.Y) + end.Y, 2));
        int steps = StepsFor(0.75 * Math.Max(bendA, bendB));
        for (int step = 1; step <= steps; step++)
        {
            double t = (double)step / steps;
            double u = 1 - t;
            double a = u * u * u;
            double b = 3 * u * u * t;
            double c = 3 * u * t * t;
            double d = t * t * t;
            points.Add(((a * start.X) + (b * first.X) + (c * second.X) + (d * end.X), (a * start.Y) + (b * first.Y) + (c * second.Y) + (d * end.Y)));
        }
    }

    /// <summary>Gives the number of lines for a curve whose error with one line is given.</summary>
    /// <remarks>
    /// <para>Purpose: The error of a chord falls with the square of the number of steps.</para>
    /// <para>When to use: By the curve methods.</para>
    /// <para>Expected outcome: From 1 to <see cref="MaxCurveSteps"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="singleStepError">The error when the curve is one line.</param>
    private static int StepsFor(double singleStepError) =>
        Math.Clamp((int)Math.Ceiling(Math.Sqrt(singleStepError / FlatnessTolerance)), 1, MaxCurveSteps);

    /// <summary>Makes the contour of a rounded rectangle, turned if the element says so.</summary>
    /// <remarks>
    /// <para>Purpose: Each corner is a quarter circle of <see cref="CornerSteps"/> lines.</para>
    /// <para>When to use: For each <c>rect</c>.</para>
    /// <para>Expected outcome: The contour in the file's coordinates.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a transform other than <c>rotate</c>.</para>
    /// </remarks>
    /// <param name="name">The file's name.</param>
    /// <param name="element">The <c>rect</c>.</param>
    private static ImmutableArray<(double X, double Y)> Rectangle(string name, XElement element)
    {
        double Attribute(string attribute, double fallback) =>
            element.Attribute(attribute) is { } value ? double.Parse(value.Value, CultureInfo.InvariantCulture) : fallback;

        double x = Attribute("x", 0);
        double y = Attribute("y", 0);
        double width = Attribute("width", 0);
        double height = Attribute("height", 0);
        double rx = Attribute("rx", Attribute("ry", 0));
        double ry = Attribute("ry", rx);
        var points = new List<(double X, double Y)>();
        (double Cx, double Cy, double StartDegrees)[] corners =
        [
            (x + width - rx, y + ry, -90), (x + width - rx, y + height - ry, 0), (x + rx, y + height - ry, 90), (x + rx, y + ry, 180),
        ];
        foreach ((double cx, double cy, double start) in corners)
        {
            for (int step = 0; step <= CornerSteps; step++)
            {
                double angle = (start + (90.0 * step / CornerSteps)) * Math.PI / 180.0;
                points.Add((cx + (rx * Math.Cos(angle)), cy + (ry * Math.Sin(angle))));
            }
        }

        string? transform = (string?)element.Attribute("transform");
        if (transform is null)
        {
            return [.. points];
        }

        Match rotate = Regex.Match(transform, @"^\s*rotate\(([^)]*)\)\s*$");
        double[] values = rotate.Success ? Numbers(name, rotate.Groups[1].Value) : [];
        if (!rotate.Success || (values.Length != 1 && values.Length != 3))
        {
            throw new FormatException($"{name}: the transform {transform} is not supported.");
        }

        double radians = values[0] * Math.PI / 180.0;
        (double ox, double oy) = values.Length == 3 ? (values[1], values[2]) : (0.0, 0.0);
        double cos = Math.Cos(radians);
        double sin = Math.Sin(radians);
        return [.. points.Select(point => (ox + ((point.X - ox) * cos) - ((point.Y - oy) * sin), oy + ((point.X - ox) * sin) + ((point.Y - oy) * cos)))];
    }
}
