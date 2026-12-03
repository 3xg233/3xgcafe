using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace AgentHud
{
    /// <summary>
    /// 发送链路的诊断日志（追加写，永不抛异常）。
    /// 位置：%APPDATA%\3xgcafe\Agent-Endfield\send.log —— 与旧版本保持同一路径，便于对照。
    /// 只看这一个文件就能复原一次发送经历的每一步。
    /// </summary>
    public static class SendJournal
    {
        public static string FilePath
        {
            get { return System.IO.Path.Combine(UserSettings.DataDir, "send.log"); }
        }

        public static void Step(string message)
        {
            try
            {
                Directory.CreateDirectory(UserSettings.DataDir);
                string line = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                              + "  " + message + Environment.NewLine;
                File.AppendAllText(FilePath, line, new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // 日志失败不能影响发送
            }
        }
    }
}
