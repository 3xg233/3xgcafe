using System;
using System.Globalization;
using System.IO;

namespace AgentHud
{
    /// <summary>
    /// 等待中的发送标记：进程在"等回答"期间被重启（升级、崩溃）时，
    /// 下次启动可以接着等，而不是把这一轮的摘要永远丢掉。
    /// 内容只有一行 "baseTurn"，读写都用绝对路径。
    /// </summary>
    internal static class PendingSend
    {
        static string FilePath()
        {
            string dir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "3xgcafe", "Agent");
            return System.IO.Path.Combine(dir, "pending.txt");
        }

        public static void Save(int baseTurn)
        {
            try
            {
                string p = FilePath();
                string dir = System.IO.Path.GetDirectoryName(p);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(p, baseTurn.ToString(CultureInfo.InvariantCulture));
            }
            catch { }
        }

        public static bool TryLoad(out int baseTurn)
        {
            baseTurn = 0;
            try
            {
                string p = FilePath();
                if (!File.Exists(p)) return false;
                string raw = File.ReadAllText(p).Trim();
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out baseTurn);
            }
            catch { return false; }
        }

        public static void Clear()
        {
            try { File.Delete(FilePath()); } catch { }
        }
    }
}
