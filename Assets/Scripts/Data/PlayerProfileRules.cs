using System;
using System.Globalization;
using System.Text;

namespace Slidoo
{
    public static class PlayerProfileRules
    {
        public static string CleanName(string input)
        {
            var result = new StringBuilder();
            bool space = false;
            foreach (char c in (input ?? "").Trim())
            {
                if (char.IsWhiteSpace(c)) { space = result.Length > 0; continue; }
                if (char.IsControl(c) || c == '<' || c == '>') continue;
                if (space) { result.Append(' '); space = false; }
                result.Append(c);
            }
            return result.ToString();
        }
        public static bool ValidName(string input)
        {
            int count = new StringInfo(CleanName(input)).LengthInTextElements;
            return count >= 1 && count <= 24;
        }
    }
}
