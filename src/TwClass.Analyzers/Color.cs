#pragma warning disable IDE0130 // The shared code uses these names.
namespace Avalonia.Media;

/// <summary>
/// Has as much of Avalonia's Color as the shared code needs to tell whether a theme has a valid color.
/// </summary>
internal readonly record struct Color(byte A, byte R, byte G, byte B)
{
    /// <summary>
    /// The CSS names in Avalonia. The shared code knows transparent and rebeccapurple itself.
    /// </summary>
    private static readonly HashSet<string> Names = new(
        """
        aliceblue antiquewhite aqua aquamarine azure beige bisque black blanchedalmond blue blueviolet brown burlywood
        cadetblue chartreuse chocolate coral cornflowerblue cornsilk crimson cyan darkblue darkcyan darkgoldenrod darkgray
        darkgreen darkkhaki darkmagenta darkolivegreen darkorange darkorchid darkred darksalmon darkseagreen darkslateblue
        darkslategray darkturquoise darkviolet deeppink deepskyblue dimgray dodgerblue firebrick floralwhite forestgreen
        fuchsia gainsboro ghostwhite gold goldenrod gray green greenyellow honeydew hotpink indianred indigo ivory khaki
        lavender lavenderblush lawngreen lemonchiffon lightblue lightcoral lightcyan lightgoldenrodyellow lightgray lightgreen
        lightpink lightsalmon lightseagreen lightskyblue lightslategray lightsteelblue lightyellow lime limegreen linen magenta
        maroon mediumaquamarine mediumblue mediumorchid mediumpurple mediumseagreen mediumslateblue mediumspringgreen
        mediumturquoise mediumvioletred midnightblue mintcream mistyrose moccasin navajowhite navy oldlace olive olivedrab
        orange orangered orchid palegoldenrod palegreen paleturquoise palevioletred papayawhip peachpuff peru pink plum
        powderblue purple red rosybrown royalblue saddlebrown salmon sandybrown seagreen seashell sienna silver skyblue
        slateblue slategray snow springgreen steelblue tan teal thistle tomato turquoise violet wheat white whitesmoke yellow
        yellowgreen
        """.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries),
        StringComparer.OrdinalIgnoreCase);

    public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);

    public static Color FromRgb(byte r, byte g, byte b) => new(byte.MaxValue, r, g, b);

    /// <summary>
    /// Only the default theme gets here, with colors that are valid.
    /// </summary>
    public static Color Parse(string value) => value.StartsWith("#", StringComparison.Ordinal) ? default : throw new FormatException();

    public static bool TryParse(string name, out Color color)
    {
        color = default;
        return Names.Contains(name);
    }
}

internal static class Colors
{
    public static Color Transparent => default;
}
