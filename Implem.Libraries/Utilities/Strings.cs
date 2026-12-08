using System;
using System.Globalization;
using System.Linq;
namespace Implem.Libraries.Utilities
{
    public static class Strings
    {
        public static string MaxLength(this string self, int maxLength)
        {
            return self?.Length > maxLength
                ? self.Substring(0, maxLength)
                : self ?? string.Empty;
        }

        public static string TruncateWithoutSplittingSurrogates(
            this string self,
            int maxLength)
        {
            if (self == null || maxLength <= 0)
            {
                return string.Empty;
            }
            if (self.Length <= maxLength)
            {
                return self;
            }
            var length = char.IsHighSurrogate(self[maxLength - 1])
                ? maxLength - 1
                : maxLength;
            return self.Substring(
                0,
                length);
        }

        public static bool IsNullOrEmpty(this string self)
            => string.IsNullOrEmpty(self);

        public static bool IsNullOrWhiteSpace(this string self)
            => string.IsNullOrWhiteSpace(self);

        public static bool IsNoValidCharacters(this string self)
            => self.IsNullOrEmpty() || self.IsNullOrWhiteSpace();

        public static string IsNotEmpty(this string self, string trueStr = null)
        {
            return !self.IsNullOrEmpty()
                ? trueStr != null
                    ? trueStr
                    : self
                : string.Empty;
        }

        public static string NewGuid()
        {
            return Guid.NewGuid()
                .ToString()
                .Replace("-", string.Empty)
                .ToUpper();
        }

        public static string Tab(int number)
        {
            return ("{0, " + (number * 4).ToString() + "}").Params("");
        }

        public static string ToLowerFirstChar(this string self)
        {
            var strTemp = self;
            return !self.IsNullOrEmpty()
                ? strTemp.Length == 1
                    ? strTemp = strTemp.ToLower()
                    : strTemp = char.ToLower(strTemp[0]) + strTemp.Substring(1)
                : strTemp;
        }

        public static string ToUpperFirstChar(this string self)
        {
            return !self.IsNullOrEmpty()
                ? self.Length == 1
                    ? self.ToUpper()
                    : char.ToUpper(self[0]) + self.Substring(1)
                : self;
        }

        public static string CutBracket(this string self, string bracket)
        {
            return self.StartsWith(bracket) && self.EndsWith(bracket)
                ? self.Substring(1, self.Length - 2)
                : self;
        }

        public static string CutEnd(this string self, string endsWith)
        {
            return self?.EndsWith(endsWith) == true
                ? self.Substring(0, self.Length - endsWith.Length)
                : self;
        }

        public static string CoalesceEmpty(params string[] args)
        {
            return args
                .Where(o => !o.IsNullOrEmpty())
                .FirstOrDefault() ?? string.Empty;
        }

        public static string NoSpace(this string self, bool noSpace = true)
        {
            return noSpace
                ? self.SplitReturn().Select(o => o.Trim()).Join(string.Empty)
                : self;
        }

        public static string Params(this string format, params object[] args)
        {
            return args.Any()
                ? string.Format(format, args)
                : string.Empty;
        }

        public static int IndexOf(this string self, string value, CompareOptions compareOptions)
        {
            return CultureInfo.CurrentCulture.CompareInfo.IndexOf(self, value, compareOptions);
        }

        public static string EnclosedString(string self)
        {
            var started = false;
            var openCount = 0;
            for (var count = 0; count < self.Length; count++)
            {
                switch (self[count])
                {
                    case '(':
                        openCount++;
                        started = true;
                        break;
                    case ')':
                        openCount--;
                        if (started && openCount == 0)
                        {
                            return self.Substring(0, count + 1);
                        }
                        break;
                }

            }
            return self;
        }

        public static string ChangePrefixNumber(this string self, int number)
        {
            var before = self.RegexFirst("[0-9]+$");
            return before != string.Empty
                ? self.Substring(0, self.Length - before.Length) + (before.ToInt() + number)
                : self + number;
        }

        public static T ToEnum<T>(this string self, T defaultValue = default(T), bool ignoreCase = true) where T : struct, Enum
        {
            T result;
            if (!Enum.TryParse(self, ignoreCase, out result))
            {
                result = defaultValue;
            }
            return result;
        }

        public static string StringInJson(this string self)
        {
            if (self.IsNullOrEmpty()) return string.Empty;
            var json = self.ToSingleList().ToJson();
            return $"{json.Substring(1, json.Length - 2)}";
        }

        public static string NormalizeYenSymbol(this object self)
        {
            return self.NormalizeYenSymbol(cultureInfo: CultureInfo.GetCultureInfo("ja-JP"));
        }

        public static string NormalizeYenSymbol(this object self, CultureInfo cultureInfo)
        {
            if (self == null) return null;
            var value = self.ToString().Trim();
            if (value.IsNullOrEmpty())
            {
                return value;
            }
            var currencySymbol = cultureInfo?.NumberFormat?.CurrencySymbol;
            if (currencySymbol != "¥" && currencySymbol != "￥")
            {
                return value;
            }
            if (value[0] == '\\' || value[0] == '¥' || value[0] == '￥')
            {
                value = currencySymbol + value.Substring(1);
            }
            else if (value.Length >= 2
                && value[0] == '-'
                && (value[1] == '\\' || value[1] == '¥' || value[1] == '￥'))
            {
                value = "-" + currencySymbol + value.Substring(2);
            }
            return value;
        }
    }
}
