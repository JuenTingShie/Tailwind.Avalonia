using System.Text;
using System.Xml;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace TwClass.Analyzers;

/// <summary>
/// The text of a property of the library in an AXAML file, and where each character of it is in the file. The two differ
/// where the file has a line break of two characters or an entity such as &amp;#10;.
/// </summary>
internal sealed class PropertyText(string source)
{
    private readonly StringBuilder _text = new();
    private readonly List<int> _starts = [];
    private readonly List<int> _ends = [];

    public string Text => _text.ToString();

    /// <summary>
    /// Finds each place in an AXAML file that sets a property. Text such as {x:Static ...} is left out, because the value
    /// is somewhere else.
    /// </summary>
    /// <param name="source">The text of the file.</param>
    /// <param name="lines">Its lines.</param>
    /// <param name="property">The name of the property, such as Tw.Theme.</param>
    public static List<PropertyText> FindAll(string source, TextLineCollection lines, string property)
    {
        var found = new List<PropertyText>();
        using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        PropertyText? open = null;

        try
        {
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        if (IsProperty())
                        {
                            open = reader.IsEmptyElement ? null : new PropertyText(source);
                        }

                        while (reader.MoveToNextAttribute())
                        {
                            if (IsProperty() && !reader.Value.StartsWith('{'))
                            {
                                var text = new PropertyText(source);
                                text.Append(reader.Value, source.IndexOfAny(['"', '\''], Position()) + 1);
                                found.Add(text);
                            }
                        }

                        break;

                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace:
                        open?.Append(reader.Value, Position());
                        break;

                    case XmlNodeType.EndElement when open is not null && IsProperty():
                        found.Add(open);
                        open = null;
                        break;
                }
            }
        }
        catch (XmlException)
        {
            // Avalonia reports this one.
        }

        return found;

        bool IsProperty() =>
            reader.LocalName == property &&
            (reader.NamespaceURI == "using:TwClass" || reader.NamespaceURI.Split(';')[0] == "clr-namespace:TwClass");

        int Position()
        {
            var line = (IXmlLineInfo)reader;
            return lines.GetPosition(new LinePosition(line.LineNumber - 1, line.LinePosition - 1));
        }
    }

    /// <summary>
    /// Whether an additional file is one of Avalonia.
    /// </summary>
    public static bool IsAxaml(AdditionalText file) =>
        file.Path.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase) || file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Adds a part that starts at a position in the file.
    /// </summary>
    public void Append(string value, int position)
    {
        foreach (var character in value)
        {
            var length = LengthAt(character, position);
            _text.Append(character);
            _starts.Add(position);
            position = Math.Min(position + length, source.Length);
            _ends.Add(position);
        }
    }

    public TextSpan ToSource(int start, int length)
    {
        // Nothing is there, as after the colon of "--spacing:;", so point at the character before.
        if (length == 0)
        {
            (start, length) = (Math.Max(Math.Min(start, _starts.Count) - 1, 0), 1);
        }

        return TextSpan.FromBounds(_starts[start], _ends[start + length - 1]);
    }

    private int LengthAt(char character, int position)
    {
        if (position < source.Length && source[position] == '&' && source.IndexOf(';', position) is >= 0 and var end)
        {
            return end + 1 - position;
        }

        return character is '\n' or ' ' && position + 1 < source.Length && source[position] == '\r' && source[position + 1] == '\n' ? 2 : 1;
    }
}
