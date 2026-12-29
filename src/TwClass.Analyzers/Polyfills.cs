#pragma warning disable IDE0130 // The compiler looks for these names.

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit;
}

namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Parameter)]
    internal sealed class NotNullWhenAttribute(bool returnValue) : Attribute
    {
        public bool ReturnValue { get; } = returnValue;
    }
}

namespace System
{
    internal readonly struct Index(int value, bool fromEnd = false)
    {
        public int GetOffset(int length) => fromEnd ? length - value : value;

        public static implicit operator Index(int value) => new(value);
    }

    internal readonly struct Range(Index start, Index end)
    {
        public Index Start { get; } = start;

        public Index End { get; } = end;

        public static Range StartAt(Index start) => new(start, new Index(0, fromEnd: true));

        public static Range EndAt(Index end) => new(0, end);
    }

    /// <summary>
    /// What .NET has and .NET Standard 2.0 does not, as far as the shared code uses it.
    /// </summary>
    internal static class Polyfills
    {
        private const StringSplitOptions Trim = (StringSplitOptions)2;

        extension(StringSplitOptions)
        {
            public static StringSplitOptions TrimEntries => Trim;
        }

        extension(char)
        {
            public static bool IsAsciiLetter(char value) => (char)(value | 0x20) is >= 'a' and <= 'z';

            public static bool IsAsciiLetterOrDigit(char value) => char.IsAsciiLetter(value) || value is >= '0' and <= '9';

            public static bool IsAsciiHexDigit(char value) => value is >= '0' and <= '9' || (char)(value | 0x20) is >= 'a' and <= 'f';
        }

        extension(double)
        {
            public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        }

        extension(Convert)
        {
            public static byte[] FromHexString(string hex) =>
                [.. Enumerable.Range(0, hex.Length / 2).Select(index => Convert.ToByte(hex.Substring(index * 2, 2), 16))];
        }

        extension(string text)
        {
            public bool StartsWith(char value) => text.Length > 0 && text[0] == value;

            public bool EndsWith(char value) => text.Length > 0 && text[text.Length - 1] == value;

            public bool Contains(char value) => text.IndexOf(value) >= 0;

            public bool Contains(string value, StringComparison comparison) => text.IndexOf(value, comparison) >= 0;

            public string[] Split(char separator, StringSplitOptions options)
            {
                var parts = text.Split(separator).Select(part => (options & Trim) != 0 ? part.Trim() : part);
                return [.. parts.Where(part => (options & StringSplitOptions.RemoveEmptyEntries) == 0 || part.Length > 0)];
            }
        }

        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value) =>
            (key, value) = (pair.Key, pair.Value);
    }
}
