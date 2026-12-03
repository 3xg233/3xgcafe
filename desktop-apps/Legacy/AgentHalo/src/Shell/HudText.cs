using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AgentHud
{
    /// <summary>
    /// 文本格式化：纯函数，不碰控件、不碰状态，所以可以单独验证。
    /// </summary>
    public sealed partial class HudWindow
    {
        /// <summary>把 token 数压成 1.2k / 3.4M 这种短写法。</summary>
        internal static string FmtTok(long v)
        {
            if (v >= 1000000) return (v / 1000000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M";
            if (v >= 1000) return (v / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
            return v.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>把「多少秒之前」压成 12s AGO / 3m AGO / 2.1h AGO。</summary>
        internal static string AgeText(double seconds)
        {
            if (seconds < 0) return "";
            if (seconds < 60) return seconds.ToString("0", CultureInfo.InvariantCulture) + "s AGO";
            if (seconds < 3600) return (seconds / 60).ToString("0", CultureInfo.InvariantCulture) + "m AGO";
            return (seconds / 3600).ToString("0.0", CultureInfo.InvariantCulture) + "h AGO";
        }

        /// <summary>把多行文本压成一行（用户 prompt 里常带换行）。</summary>
        internal static string Flatten(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Regex.Replace(s, @"\s+", " ").Trim();
        }
    }

    /// <summary>时间跨度的整秒取整（扩展方法必须住在静态类里）。</summary>
    internal static class SpanExtensions
    {
        public static int Seconds(this TimeSpan span) { return (int)Math.Max(0, span.TotalSeconds); }
    }
}
