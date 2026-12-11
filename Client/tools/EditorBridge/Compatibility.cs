using System.Collections.Generic;

// Netstandard/Mono compatibility only; do not change the linked codec's rules.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}

namespace Dravio.Integration.SliceWire
{
    internal static class UnicodeScalars
    {
        // SliceCodec.Raw already rejects unpaired surrogates. Count Unicode
        // scalar values rather than UTF-16 units, as its .NET 8 path does.
        public static IEnumerable<int> EnumerateRunes(this string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]))
                {
                    if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1]))
                        throw new System.FormatException("Invalid Unicode");
                    yield return char.ConvertToUtf32(text[i], text[++i]);
                }
                else
                {
                    if (char.IsLowSurrogate(text[i])) throw new System.FormatException("Invalid Unicode");
                    yield return text[i];
                }
            }
        }
    }
}
