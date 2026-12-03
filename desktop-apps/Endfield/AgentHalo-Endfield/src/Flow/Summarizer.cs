using System;
using System.Threading.Tasks;

namespace AgentHud
{
    /// <summary>把一段自由文本压成一句话摘要：去 Markdown、折叠空白、截断。</summary>
    public static class Summarizer
    {
        public const int MaxLength = 150;

        public static string Make(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            string s = text.Replace("\r", " ").Replace("\n", " ");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"[#*`>\[\]\(\)\|]", " ");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();

            if (s.Length > MaxLength) s = s.Substring(0, MaxLength).TrimEnd() + "\u2026";
            return s;
        }
    }
}
