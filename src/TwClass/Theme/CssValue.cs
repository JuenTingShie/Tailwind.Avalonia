namespace TwClass.Theme;

/// <summary>
/// The types of the theme variables, and of what the CSS properties take.
/// </summary>
[Flags]
internal enum CssTypes
{
    None = 0,
    Color = 1,

    /// <summary>
    /// A length that is 0 or more. One in em is relative to the font size of the element that uses the variable.
    /// </summary>
    Length = 1 << 1,

    NegativeLength = 1 << 2,
    Integer = 1 << 3,
    Fraction = 1 << 4,
    Time = 1 << 5,
    Shadow = 1 << 6,
    Easing = 1 << 7,
    Fonts = 1 << 8,
    Ratio = 1 << 9,
    Animation = 1 << 10,

    AnyLength = Length | NegativeLength,
    Number = Integer | Fraction,
}

/// <summary>
/// The value of a theme variable as Tailwind writes it into the style sheet.
/// </summary>
internal readonly record struct CssValue(CssTypes Type, string Text)
{
    public string Description => Type switch
    {
        CssTypes.Color => "a color",
        CssTypes.Length => "a length",
        CssTypes.NegativeLength => "a negative length",
        CssTypes.Integer or CssTypes.Fraction => "a number",
        CssTypes.Time => "a time",
        CssTypes.Shadow => "a shadow",
        CssTypes.Easing => "an easing",
        CssTypes.Fonts => "a list of fonts",
        CssTypes.Ratio => "a ratio",
        _ => "an animation",
    };
}
