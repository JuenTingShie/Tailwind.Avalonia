using System.Text;
using Microsoft.CodeAnalysis.Text;

namespace TwClass.Analyzers;

/// <summary>
/// The text of a theme, and where each character of it is in the file. The two differ where the file has a line break of
/// two characters or an entity such as &amp;#10;.
/// </summary>
internal sealed class ThemeText(string source)
{
    private readonly StringBuilder _text = new();
    private readonly List<int> _starts = [];
    private readonly List<int> _ends = [];

    public string Text => _text.ToString();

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
