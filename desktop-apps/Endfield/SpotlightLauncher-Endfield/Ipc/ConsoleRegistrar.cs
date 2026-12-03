using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SpotlightLauncher.Ipc;

/// <summary>
/// 启动时向正在运行的 3xgcafe Console 登记自己，让面板无需人工配置即可
/// 建立/刷新卡片，并在**程序被移动**后自动把卡片指向新位置。
/// 面板未运行时会静默失败 —— 面板下次启动会扫描目录自行发现本工具。
/// 协议见 3xgcafeConsole/ECOSYSTEM.md。
/// </summary>
public static class ConsoleRegistrar
{
    /// <summary>面板监听的注册通道（固定名称，全生态约定）。</summary>
    private const string RegistryPipe = "3xgcafe-Console-Endfield-Registry";

    /// <summary>产品描述前缀，用于剥离出简洁的副标题。</summary>
    private const string SeriesTag = "3xgcafe 系列 · ";

    private const int TimeoutMs = 700;

    /// <summary>
    /// 把自己登记到面板。
    /// </summary>
    /// <param name="id">工具 Id，须与状态通道名 <c>3xgcafe-&lt;Id&gt;</c> 一致。</param>
    /// <param name="actions">面板卡片上要显示的快捷指令（label 为按钮文字，cmd 为通道指令）。</param>
    public static void Announce(string id, params (string Label, string Cmd)[] actions)
        => _ = Task.Run(() => SendAsync(id, actions));

    private static async Task SendAsync(string id, (string Label, string Cmd)[] actions)
    {
        try
        {
            string exe = Environment.ProcessPath ?? "";
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                return;

            // 名称/描述/版本直接取自自身 exe 的版本信息，避免与 csproj 里的定义重复维护
            FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exe);
            string name = (vi.ProductName ?? "").Trim();
            if (name.Length == 0)
                return;

            string desc = (vi.FileDescription ?? "").Trim();
            if (desc.StartsWith(SeriesTag, StringComparison.Ordinal))
                desc = desc.Substring(SeriesTag.Length).Trim();

            var payload = new Dictionary<string, object>
            {
                ["cmd"] = "register",
                ["id"] = id,
                ["name"] = name,
                ["subtitle"] = desc,
                ["exePath"] = exe,
                ["pipeName"] = "3xgcafe-" + id,
                ["runValueName"] = "3xgcafe-" + id,
                ["version"] = (vi.FileVersion ?? "").Trim(),
                ["ver"] = 1
            };

            if (actions.Length > 0)
            {
                var list = new List<Dictionary<string, string>>();
                foreach ((string label, string cmd) in actions)
                    list.Add(new Dictionary<string, string> { ["label"] = label, ["cmd"] = cmd });
                payload["actions"] = list;
            }

            using var client = new NamedPipeClientStream(
                ".", RegistryPipe, PipeDirection.InOut, PipeOptions.Asynchronous);
            using var cts = new CancellationTokenSource(TimeoutMs);

            await client.ConnectAsync(TimeoutMs, cts.Token).ConfigureAwait(false);

            using var writer = new StreamWriter(client, new UTF8Encoding(false), 1024, leaveOpen: true)
            {
                AutoFlush = true
            };
            await writer.WriteLineAsync(JsonSerializer.Serialize(payload)).ConfigureAwait(false);
        }
        catch
        {
            // 面板没在运行 / 连接超时 / 管道繁忙 —— 都不影响工具自身运行
        }
    }
}
