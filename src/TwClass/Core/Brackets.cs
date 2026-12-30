namespace TwClass.Core;

/// <summary>
/// Finds the parts of a class. The build check and the Visual Studio extension use this file too.
/// </summary>
internal static class Brackets
{
    /// <summary>
    /// Finds the first place of a character that is not in brackets or parentheses, or -1: the colon after a variant and the
    /// slash in front of a modifier. Those in bg-[url(avares://a/b.png)] and text-(length:--name) are part of the value.
    /// </summary>
    public static int IndexOutside(ReadOnlySpan<char> text, char character)
    {
        var first = text.IndexOfAny('[', '(', character);

        // Most classes have neither.
        if (first < 0 || text[first] == character)
        {
            return first;
        }

        var depth = 0;
        var isInParentheses = false;

        for (var index = first; index < text.Length; index++)
        {
            var current = text[index];

            if (current == character && depth == 0 && !isInParentheses)
            {
                return index;
            }

            // Only the brackets around a value count, not what is in it.
            isInParentheses = depth == 0 && (current == '(' || (isInParentheses && current != ')'));
            depth += isInParentheses ? 0 : current == '[' ? 1 : current == ']' ? -1 : 0;
        }

        return -1;
    }
}
