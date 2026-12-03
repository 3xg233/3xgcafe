using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ThreeXGCafeConsole;

/// <summary>卡片上的快捷操作（走工具的命名管道通道）。</summary>
public sealed class ToolAction
{
    public string Label { get; set; } = "";
    public string Cmd { get; set; } = "";
    public Dictionary<string, string>? Args { get; set; }
}

/// <summary>
/// 一个被管理工具的定义。**新增工具只需往 tools.json 里加一条**，
/// 面板无需改动代码即可显示卡片、启停、状态与快捷操作。
/// </summary>
public sealed class ToolDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string ExePath { get; set; } = "";

    /// <summary>命名管道名（工具侧 = "3xgcafe-" + 工具Id）；留空表示该工具暂无状态通道。</summary>
    public string PipeName { get; set; } = "";

    /// <summary>开机自启的注册表值名（HKCU\...\Run），默认取 Id。</summary>
    public string RunValueName { get; set; } = "";

    /// <summary>内置工具（不可删除）。扫描发现的第三方工具为 false，可被移除。</summary>
    public bool BuiltIn { get; set; }

    /// <summary>工具版本号（来自 exe 文件版本信息，仅供显示与排查）。</summary>
    public string Version { get; set; } = "";

    public List<ToolAction> QuickActions { get; set; } = new();

    [JsonIgnore]
    public string EffectiveRunValueName => string.IsNullOrWhiteSpace(RunValueName) ? Id : RunValueName;

    [JsonIgnore]
    public string ProcessName => string.IsNullOrEmpty(ExePath)
        ? Id
        : Path.GetFileNameWithoutExtension(ExePath);
}

public sealed class ToolConfig
{
    public List<ToolDefinition> Tools { get; set; } = new();

    /// <summary>
    /// 自动检索目录：面板启动与点「扫描」时会遍历这些目录（含一级子目录），
    /// 把识别到的 3xgcafe 生态工具自动加入卡片列表。留空则使用默认目录。
    /// </summary>
    public List<string> ScanFolders { get; set; } = new();
}

/// <summary>tools.json 的读写（%APPDATA%\3xgcafe\Console\tools.json）。首次运行自动生成默认配置。</summary>
public static class ToolConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string ConfigDir
    {
        get
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                root = Path.Combine(profile, "AppData", "Roaming");
            }
            return Path.Combine(root, "3xgcafe", "Console-Endfield");
        }
    }

    public static string ConfigPath => Path.Combine(ConfigDir, "tools.json");

    /// <summary>
    /// 默认便携版目录。依次尝试：
    ///   1. 面板自身所在目录（便携版通常集中存放，目录改名或整体移动后依然有效）；
    ///   2. <c>桌面\3xgcafe\desktop-apps\便携版</c>；
    ///   3. <c>桌面\3xgcafe\Current version\便携版</c>（旧目录结构兼容）。
    /// </summary>
    public static string DefaultToolDir
    {
        get
        {
            // 1) 面板自己所在目录：只要同目录下还有别的 3xgcafe-*.exe，就认定这里是便携版集合
            try
            {
                string? self = Path.GetDirectoryName(Environment.ProcessPath);
                if (!string.IsNullOrEmpty(self) && Directory.Exists(self))
                {
                    foreach (string f in Directory.GetFiles(self, Ecosystem.ExePrefix + "*.exe"))
                    {
                        if (!string.Equals(f, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                            return self;
                    }
                }
            }
            catch { }

            // 2)(3) 兜底路径
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktop))
                desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");

            string current = Path.Combine(desktop, "3xgcafe", "desktop-apps", "便携版");
            if (Directory.Exists(current))
                return current;

            string legacy = Path.Combine(desktop, "3xgcafe", "Current version", "便携版");
            if (Directory.Exists(legacy))
                return legacy;

            return current;
        }
    }

    public static ToolConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var cfg = JsonSerializer.Deserialize<ToolConfig>(File.ReadAllText(ConfigPath), JsonOptions);
                if (cfg is { Tools.Count: > 0 })
                {
                    cfg.ScanFolders ??= new List<string>();

                    foreach (ToolDefinition t in cfg.Tools)
                        Normalize(t);

                    // 补齐内置工具后来新增的默认快捷操作（例如「设置」），
                    // 老配置文件无需手工重建也能获得新按钮
                    MergeBuiltInActions(cfg);

                    // 目录整理 / 程序移动后 exePath 会失效，这里按文件名重新定位
                    if (HealPaths(cfg))
                        Save(cfg);

                    return cfg;
                }
            }
        }
        catch
        {
            // 配置损坏时重建默认配置
        }

        var fresh = CreateDefault();
        Save(fresh);
        return fresh;
    }

    public static void Save(ToolConfig config)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, JsonOptions));
        }
        catch
        {
            // 保存失败不阻断使用
        }
    }

    private static void Normalize(ToolDefinition t)
    {
        t.Name ??= t.Id;
        t.Subtitle ??= "";
        t.ExePath ??= "";
        t.RunValueName ??= "";
        t.PipeName ??= "";
        t.Version ??= "";
        t.QuickActions ??= new List<ToolAction>();
    }

    /// <summary>实际生效的扫描目录：配置为空时回退到默认便携版目录。</summary>
    public static List<string> EffectiveScanFolders(ToolConfig cfg)
    {
        var list = new List<string>();
        if (cfg.ScanFolders != null)
        {
            foreach (string f in cfg.ScanFolders)
            {
                if (!string.IsNullOrWhiteSpace(f) && !list.Contains(f))
                    list.Add(f);
            }
        }

        if (list.Count == 0)
            list.Add(DefaultToolDir);

        return list;
    }

    /// <summary>
    /// 修正失效的 <see cref="ToolDefinition.ExePath"/>：程序被移动或目录被整理后，
    /// 按「原文件名 → 命名约定」的顺序在已知扫描目录里重新定位，避免卡片指向不存在的路径。
    /// 返回是否发生了修正。
    /// </summary>
    private static bool HealPaths(ToolConfig cfg)
    {
        List<string> dirs = EffectiveScanFolders(cfg);
        bool changed = false;

        foreach (ToolDefinition t in cfg.Tools)
        {
            if (!string.IsNullOrEmpty(t.ExePath) && File.Exists(t.ExePath))
                continue;

            string? hit = null;

            // 1) 先按原文件名找（文件名比目录稳定）
            string original = Path.GetFileName(t.ExePath);
            if (!string.IsNullOrEmpty(original))
                hit = FindIn(dirs, original);

            // 2) 再按生态命名约定 3xgcafe-<Id>.exe 找
            hit ??= FindIn(dirs, Ecosystem.ExePrefix + t.Id + ".exe");

            // 3) 最后退到「任何名字里含 Id 的 3xgcafe-*.exe」
            if (hit == null)
            {
                foreach (string d in dirs)
                {
                    if (!Directory.Exists(d))
                        continue;
                    try
                    {
                        foreach (string f in Directory.GetFiles(d, Ecosystem.ExePrefix + "*.exe"))
                        {
                            if (Path.GetFileNameWithoutExtension(f)
                                .EndsWith(t.Id, StringComparison.OrdinalIgnoreCase))
                            {
                                hit = f;
                                break;
                            }
                        }
                    }
                    catch { }
                    if (hit != null)
                        break;
                }
            }

            if (hit != null)
            {
                t.ExePath = hit;
                changed = true;
            }
        }

        return changed;
    }

    private static string? FindIn(List<string> dirs, string fileName)
    {
        foreach (string d in dirs)
        {
            if (string.IsNullOrWhiteSpace(d))
                continue;

            string candidate = Path.Combine(d, fileName);
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    /// <summary>
    /// 为内置工具补齐默认快捷操作（按 Id 匹配，只增不减）；用户自行添加的工具不受影响。
    /// </summary>
    private static void MergeBuiltInActions(ToolConfig cfg)
    {
        ToolConfig defaults = CreateDefault();

        foreach (ToolDefinition tool in cfg.Tools)
        {
            if (!tool.BuiltIn)
                continue;

            ToolDefinition? def = null;
            foreach (ToolDefinition d in defaults.Tools)
            {
                if (d.Id == tool.Id)
                {
                    def = d;
                    break;
                }
            }
            if (def == null)
                continue;

            foreach (ToolAction action in def.QuickActions)
            {
                bool exists = false;
                foreach (ToolAction a in tool.QuickActions)
                {
                    if (a.Cmd == action.Cmd)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                    tool.QuickActions.Add(action);
            }
        }
    }

    /// <summary>
    /// 把「目录扫描发现」或「工具主动注册」的结果合并进配置。
    /// 同 Id 已存在 → 就地更新（尤其是 <c>ExePath</c> 与 <c>PipeName</c>，实现位置自愈）；
    /// 不存在 → 追加新卡片。返回是否发生实质变化（调用方可据此存盘 / 重建界面）。
    /// </summary>
    public static bool Merge(ToolConfig cfg, DetectedTool d, IReadOnlyList<ToolAction>? actions = null)
    {
        if (string.IsNullOrWhiteSpace(d.Id))
            return false;

        ToolDefinition? exist = null;
        foreach (ToolDefinition t in cfg.Tools)
        {
            if (string.Equals(t.Id, d.Id, StringComparison.OrdinalIgnoreCase))
            {
                exist = t;
                break;
            }
        }

        if (exist == null)
        {
            cfg.Tools.Add(new ToolDefinition
            {
                Id = d.Id,
                Name = string.IsNullOrWhiteSpace(d.Name) ? d.Id : d.Name,
                Subtitle = d.Subtitle,
                ExePath = d.ExePath,
                PipeName = string.IsNullOrWhiteSpace(d.PipeName) ? Ecosystem.PipePrefix + d.Id : d.PipeName,
                RunValueName = string.IsNullOrWhiteSpace(d.RunValueName) ? Ecosystem.PipePrefix + d.Id : d.RunValueName,
                Version = d.Version,
                BuiltIn = d.BuiltIn,
                QuickActions = actions != null ? new List<ToolAction>(actions) : new List<ToolAction>()
            });
            return true;
        }

        bool changed = false;

        // 路径自愈：工具被移动后，以它自报 / 被扫到的新位置为准
        if (!string.IsNullOrEmpty(d.ExePath)
            && !string.Equals(exist.ExePath, d.ExePath, StringComparison.OrdinalIgnoreCase))
        {
            exist.ExePath = d.ExePath;
            changed = true;
        }

        if (!string.IsNullOrEmpty(d.PipeName) && exist.PipeName != d.PipeName)
        {
            exist.PipeName = d.PipeName;
            changed = true;
        }

        if (!string.IsNullOrEmpty(d.RunValueName) && exist.RunValueName != d.RunValueName)
        {
            exist.RunValueName = d.RunValueName;
            changed = true;
        }

        if (!string.IsNullOrEmpty(d.Version) && exist.Version != d.Version)
            exist.Version = d.Version;

        // 名称 / 副标题：内置工具沿用面板里的固定叫法，第三方工具以自报信息为准
        if (!exist.BuiltIn)
        {
            if (!string.IsNullOrWhiteSpace(d.Name) && exist.Name != d.Name)
            {
                exist.Name = d.Name;
                changed = true;
            }
            if (!string.IsNullOrWhiteSpace(d.Subtitle) && exist.Subtitle != d.Subtitle)
            {
                exist.Subtitle = d.Subtitle;
                changed = true;
            }
        }
        else if (string.IsNullOrWhiteSpace(exist.Subtitle) && !string.IsNullOrWhiteSpace(d.Subtitle))
        {
            exist.Subtitle = d.Subtitle;
            changed = true;
        }

        // 快捷操作：按 cmd 去重后追加（工具新版本新增的指令会自动出现）
        if (actions != null)
        {
            foreach (ToolAction a in actions)
            {
                bool dup = false;
                foreach (ToolAction e in exist.QuickActions)
                {
                    if (string.Equals(e.Cmd, a.Cmd, StringComparison.OrdinalIgnoreCase))
                    {
                        dup = true;
                        break;
                    }
                }
                if (!dup)
                {
                    exist.QuickActions.Add(a);
                    changed = true;
                }
            }
        }

        return changed;
    }

    /// <summary>按扫描目录检索生态工具并合并进配置。</summary>
    public static int ScanAndMerge(ToolConfig cfg)
    {
        List<DetectedTool> found = ToolProbe.ScanFolders(EffectiveScanFolders(cfg));
        int n = 0;

        foreach (DetectedTool d in found)
        {
            if (Merge(cfg, d))
                n++;
        }

        return n;
    }

    private static ToolDefinition Built(string id, string name, string subtitle, params ToolAction[] actions)
        => new()
        {
            Id = id,
            Name = name,
            Subtitle = subtitle,
            ExePath = Path.Combine(DefaultToolDir, "3xgcafe-" + id + ".exe"),
            PipeName = "3xgcafe-" + id,
            RunValueName = "3xgcafe-" + id,
            BuiltIn = true,
            QuickActions = new List<ToolAction>(actions)
        };

    private static ToolConfig CreateDefault() => new()
    {
        // 只登记真实存在的 exe：原版被重命名/移走后，这里不再生成"幽灵卡片"
        Tools = new List<ToolDefinition>
        {
            Built("Monitor", "3xgcafe Monitor", "\u684c\u9762\u6027\u80fd\u76d1\u63a7", new ToolAction { Label = "\u5524\u8d77", Cmd = "show" },
                new ToolAction { Label = "\u7f6e\u9876", Cmd = "toggle_topmost" }),
            Built("Spotlight", "3xgcafe Spotlight", "\u542f\u52a8\u5668 / \u526a\u8d34\u677f",
                new ToolAction { Label = "\u6253\u5f00", Cmd = "show" },
                new ToolAction { Label = "\u8bbe\u7f6e", Cmd = "settings" }),
            Built("Wallpaper", "3xgcafe Wallpaper", "\u684c\u9762\u56fe\u6807\u663e\u9690", new ToolAction { Label = "\u5207\u6362\u56fe\u6807", Cmd = "toggle_icons" }),
            Built("Guard", "3xgcafe Guard", "\u7a7a\u95f2\u81ea\u52a8\u9501\u5b9a",
                new ToolAction { Label = "\u7acb\u5373\u9501\u5b9a", Cmd = "lock" },
                new ToolAction { Label = "\u6682\u505c 30 \u5206", Cmd = "pause", Args = new Dictionary<string, string> { ["minutes"] = "30" } },
                new ToolAction { Label = "\u6062\u590d\u76d1\u63a7", Cmd = "resume" },
                new ToolAction { Label = "\u8bbe\u7f6e", Cmd = "settings" })
        }.Where(t => System.IO.File.Exists(t.ExePath)).ToList()
    };

}
