#if UNITY_EDITOR
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Dravio.Core.Text
{
    // Preview only. Expand the localized template, not the substitutions that may
    // include live amounts and player names. All normal locales remain unchanged.
    public static class EditorPseudoLocale
    {
        static readonly Regex Lines = new Regex(@"[^\r\n]+", RegexOptions.CultureInvariant);
        static readonly Regex Tokens = new Regex(@"\{[a-zA-Z0-9_]+\}|</?[a-zA-Z][^<>\r\n]*>",
            RegexOptions.CultureInvariant);

        public static bool Enabled { get; set; }

        public static string Expand(string template)
        {
            if (string.IsNullOrEmpty(template)) return template;
            return Lines.Replace(template, match =>
            {
                string line = match.Value;
                string body = line.TrimEnd();
                string literal = Tokens.Replace(body, "").Trim();
                bool hasWord = false;
                foreach (char c in literal)
                    if (char.IsLetter(c)) { hasWord = true; break; }
                if (!hasWord) return line;

                int count = new StringInfo(literal).LengthInTextElements;
                int extra = (int)Math.Ceiling(count * 0.4);
                string padding = extra == 1 ? "m" : " " + new string('m', extra - 1);
                return body + padding + line.Substring(body.Length);
            });
        }
    }
}
#endif
