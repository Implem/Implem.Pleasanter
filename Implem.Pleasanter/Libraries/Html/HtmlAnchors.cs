using System;
using System.Linq;
using System.Text.RegularExpressions;
namespace Implem.Pleasanter.Libraries.Html
{
    public static partial class HtmlAnchors
    {
        private static readonly string[] BlockedSchemes = { "javascript", "vbscript", "data" };
        private static readonly char[] TrimChars = Enumerable
            .Range(0, 0x21)
            .Select(static i => (char)i)
            .ToArray();
        [GeneratedRegex(
            "&#(?:[xX](?<hex>[0-9a-fA-F]+)|(?<dec>[0-9]+));?|&(?<name>colon|Tab|NewLine);")]
        private static partial Regex CharacterReference();
        [GeneratedRegex("^(?<scheme>[a-zA-Z][a-zA-Z0-9+.-]*):")]
        private static partial Regex Scheme();

        public static string Href(string href)
        {
            return IsBlocked(href: href)
                ? null
                : href;
        }

        public static bool IsBlocked(string href)
        {
            if (string.IsNullOrEmpty(href))
            {
                return false;
            }
            var url = CharacterReference().Replace(
                href,
                DecodeReference);
            url = new string(url
                .Where(static c => c != '\t' && c != '\n' && c != '\r')
                .ToArray());
            url = url.Trim(TrimChars);
            var match = Scheme().Match(url);
            return match.Success
                && BlockedSchemes.Contains(match.Groups["scheme"].Value.ToLowerInvariant());
        }

        private static string DecodeReference(Match match)
        {
            switch (match.Groups["name"].Value)
            {
                case "colon":
                    return ":";
                case "Tab":
                    return "\t";
                case "NewLine":
                    return "\n";
            }
            var hex = match.Groups["hex"].Success;
            var digits = (hex
                ? match.Groups["hex"].Value
                : match.Groups["dec"].Value).TrimStart('0');
            if (digits.Length > 7)
            {
                return "�";
            }
            var codePoint = digits.Length == 0
                ? 0
                : Convert.ToInt32(
                    digits,
                    hex
                        ? 16
                        : 10);
            return codePoint > 0
                && codePoint <= 0x10FFFF
                && (codePoint < 0xD800 || codePoint > 0xDFFF)
                    ? char.ConvertFromUtf32(codePoint)
                    : "�";
        }
    }
}
