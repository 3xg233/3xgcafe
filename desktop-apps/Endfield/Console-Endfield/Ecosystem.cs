using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace ThreeXGCafeConsole;

/// <summary>
/// 3xgcafe 生态的公共约定。第三方工具按本类中的规则实现即可被面板自动识别与接入
/// （完整规范见同目录 ECOSYSTEM.md）。
/// </summary>
public static class Ecosystem
{
    /// <summary>生态标识：exe 的「产品名称」以此开头即视为 3xgcafe 生态工具。</summary>
    public const string ProductPrefix = "3xgcafe";

    /// <summary>可执行文件命名前缀：<c>3xgcafe-&lt;工具Id&gt;.exe</c>。</summary>
    public const string ExePrefix = "3xgcafe-";

    /// <summary>状态通道命名前缀：<c>3xgcafe-&lt;工具Id&gt;</c>。</summary>
    public const string PipePrefix = "3xgcafe-";

    /// <summary>工具「主动注册」用的通道名（面板为服务端，工具为客户端）。</summary>
    public const string RegistryPipe = "3xgcafe-Console-Endfield-Registry";

    /// <summary>面板自身在生态内的 Id（扫描时会排除自己与自己的注册）。</summary>
    public const string PanelId = "Console-Endfield";

    /// <summary>产品描述前缀，用于从 FileDescription 里剥离出简洁的副标题。</summary>
    internal const string SeriesTag = "3xgcafe 系列 · ";
}

/// <summary>从可执行文件里探测到的生态工具信息（不依赖工具是否正在运行）。</summary>
public sealed class DetectedTool
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string ExePath { get; init; } = "";
    public string PipeName { get; init; } = "";
    public string RunValueName { get; init; } = "";
    public string Version { get; init; } = "";

    /// <summary>是否为 3xgcafe 内核自带工具（反之来自第三方）。</summary>
    public bool BuiltIn { get; init; }
}

/// <summary>
/// 通过文件版本信息识别生态工具。工具无需运行、无需通道即可被识别，
/// 因此「面板先启动、工具还没跑起来」的场景也能自动补卡片。
/// </summary>
public static class ToolProbe
{
    /// <summary>内置工具 Id 白名单：命中则标记为 BuiltIn（仅影响是否可删除）。</summary>
    private static readonly HashSet<string> BuiltInIds =
        new(StringComparer.OrdinalIgnoreCase) { "Monitor", "Spotlight", "Wallpaper", "Guard" };

    /// <summary>
    /// 探测单个 exe。非生态工具（产品名不以 3xgcafe 开头）返回 null。
    /// </summary>
    public static DetectedTool? Probe(string exePath)
    {
        try
        {
            if (!File.Exists(exePath))
                return null;

            FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exePath);
            string product = (vi.ProductName ?? "").Trim();

            if (!product.StartsWith(Ecosystem.ProductPrefix, StringComparison.OrdinalIgnoreCase))
                return null;

            string stem = Path.GetFileNameWithoutExtension(exePath);

            // Id 优先级：文件名 3xgcafe-<Id>.exe > 产品名 3xgcafe <Id>
            string id = "";
            if (stem.StartsWith(Ecosystem.ExePrefix, StringComparison.OrdinalIgnoreCase)
                && stem.Length > Ecosystem.ExePrefix.Length)
            {
                id = stem.Substring(Ecosystem.ExePrefix.Length);
            }
            else if (product.Length > Ecosystem.ProductPrefix.Length)
            {
                id = product.Substring(Ecosystem.ProductPrefix.Length).Trim();
            }

            if (string.IsNullOrWhiteSpace(id))
                id = stem;

            // 面板自己不进卡片列表
            if (string.Equals(id, Ecosystem.PanelId, StringComparison.OrdinalIgnoreCase))
                return null;

            string desc = (vi.FileDescription ?? "").Trim();
            if (desc.StartsWith(Ecosystem.SeriesTag, StringComparison.Ordinal))
                desc = desc.Substring(Ecosystem.SeriesTag.Length).Trim();

            return new DetectedTool
            {
                Id = id,
                Name = product.Length > 0 ? product : Ecosystem.ProductPrefix + " " + id,
                Subtitle = desc,
                ExePath = exePath,
                PipeName = Ecosystem.PipePrefix + id,
                RunValueName = Ecosystem.PipePrefix + id,
                Version = (vi.FileVersion ?? "").Trim(),
                BuiltIn = BuiltInIds.Contains(id)
            };
        }
        catch
        {
            // 读不到版本信息（无权限 / 非 PE 文件）时按"不是生态工具"处理
            return null;
        }
    }

    /// <summary>
    /// 扫描若干目录（含一级子目录）里的全部 exe，返回识别到的生态工具。
    /// 同名 Id 只保留第一个命中项。
    /// </summary>
    public static List<DetectedTool> ScanFolders(IEnumerable<string> folders)
    {
        var found = new List<DetectedTool>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string folder in folders)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                continue;

            foreach (string exe in EnumerateExes(folder))
            {
                DetectedTool? tool = Probe(exe);
                if (tool == null || !seen.Add(tool.Id))
                    continue;

                found.Add(tool);
            }
        }

        return found;
    }

    /// <summary>枚举目录及其一级子目录下的 exe（容错：无权限的子目录直接跳过）。</summary>
    private static IEnumerable<string> EnumerateExes(string folder)
    {
        var files = new List<string>();

        try { files.AddRange(Directory.GetFiles(folder, "*.exe")); }
        catch { }

        try
        {
            foreach (string sub in Directory.GetDirectories(folder))
            {
                try { files.AddRange(Directory.GetFiles(sub, "*.exe")); }
                catch { }
            }
        }
        catch { }

        return files;
    }
}
