using System;
using System.Globalization;
using System.IO;
using System.Text;
using IOPath = System.IO.Path;

namespace AgentHud
{
    /// <summary>窗口位置与全部用户可调项。唯一负责读写 settings.json 的类。</summary>
    public sealed class UserSettings
    {
        public double Left = 24.0;
        public double Top = 24.0;
        public bool Topmost = false;
        public double Opacity = 1.0;
        public bool Locked = false;
        public int BgAlpha = 255;   // 终末地版默认实底：纸就是纸，不透
        public bool Dark = false;   // 夜间主题：墨底纸字（桌面壁纸是深色时用）

        public static string DataDir
        {
            get
            {
                return IOPath.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"3xgcafe\Agent-Endfield");
            }
        }

        public static string FilePath
        {
            get { return IOPath.Combine(DataDir, "settings.json"); }
        }

        public static UserSettings Load()
        {
            var s = new UserSettings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                var root = Json.Parse(File.ReadAllText(FilePath, Encoding.UTF8)) as System.Collections.Generic.Dictionary<string, object>;
                if (root == null) return s;

                s.Left = Json.Num(Json.Get(root, "Left"), s.Left);
                s.Top = Json.Num(Json.Get(root, "Top"), s.Top);
                s.Opacity = Json.Num(Json.Get(root, "Opacity"), s.Opacity);
                s.BgAlpha = (int)Json.Num(Json.Get(root, "BgAlpha"), s.BgAlpha);
            s.Dark = ReadBool(Json.Get(root, "Dark"), s.Dark);
                s.Topmost = ReadBool(Json.Get(root, "Topmost"), s.Topmost);
                s.Locked = ReadBool(Json.Get(root, "Locked"), s.Locked);
            }
            catch (Exception)
            {
                // 配置坏了就用默认值，绝不因为配置崩溃
            }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"Left\": " + Num(Left) + ",");
                sb.AppendLine("  \"Top\": " + Num(Top) + ",");
                sb.AppendLine("  \"Topmost\": " + (Topmost ? "true" : "false") + ",");
                sb.AppendLine("  \"Opacity\": " + Num(Opacity) + ",");
                sb.AppendLine("  \"Locked\": " + (Locked ? "true" : "false") + ",");
                sb.AppendLine("  \"BgAlpha\": " + BgAlpha.ToString(CultureInfo.InvariantCulture) + ",");
                sb.AppendLine("  \"Dark\": " + (Dark ? "true" : "false"));
                sb.AppendLine("}");
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // 只影响下次启动的位置，不值得打断用户
            }
        }

        static string Num(double v)
        {
            return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }

        static bool ReadBool(object o, bool fallback)
        {
            if (o is bool) return (bool)o;
            return fallback;
        }
    }
}