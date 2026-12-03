using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ThreeXGCafeConsole;

/// <summary>工具主动上报的注册信息。</summary>
public sealed class ToolRegistration
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string ExePath { get; init; } = "";
    public string PipeName { get; init; } = "";
    public string RunValueName { get; init; } = "";
    public string Version { get; init; } = "";
    public List<ToolAction> Actions { get; init; } = new();
}

/// <summary>
/// 「工具主动注册」服务端。面板常驻监听 <see cref="Ecosystem.RegistryPipe"/>，
/// 任何 3xgcafe 生态工具启动后都可以连上来把自己登记进面板 ——
/// 用于覆盖两种场景：
///   1. 工具被移动到别处后启动，面板据此把卡片指向新路径（位置自愈）；
///   2. 第三方工具带着自己的名称/副标题/快捷指令接入生态。
/// 协议：一行 JSON 请求 → 一行 JSON 响应（与状态通道同构）。
/// </summary>
public sealed class RegistryServer : IDisposable
{
    private readonly CancellationTokenSource _cts = new();

    /// <summary>收到工具注册（可能在非 UI 线程触发，调用方自行调度）。</summary>
    public event Action<ToolRegistration>? Registered;

    public RegistryServer()
    {
        _ = Task.Run(LoopAsync);
    }

    private async Task LoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = new NamedPipeServerStream(
                    Ecosystem.RegistryPipe,
                    PipeDirection.InOut,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(_cts.Token).ConfigureAwait(false);

                // 交给独立任务处理，避免某个慢连接阻塞后续工具注册
                _ = HandleAsync(server);
                server = null;
            }
            catch (OperationCanceledException)
            {
                server?.Dispose();
                break;
            }
            catch
            {
                server?.Dispose();
            }
        }
    }

    private async Task HandleAsync(NamedPipeServerStream server)
    {
        try
        {
            using (server)
            {
                using var reader = new StreamReader(server, new UTF8Encoding(false), false, 4096, leaveOpen: true);
                using var writer = new StreamWriter(server, new UTF8Encoding(false), 4096, leaveOpen: true)
                {
                    AutoFlush = true
                };

                string? line = await reader.ReadLineAsync().ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(line))
                    return;

                ToolRegistration? reg = Parse(line);
                if (reg == null)
                {
                    await writer.WriteLineAsync(Reply(false, "注册信息格式错误")).ConfigureAwait(false);
                    return;
                }

                Registered?.Invoke(reg);
                await writer.WriteLineAsync(Reply(true, $"已登记 {reg.Name}")).ConfigureAwait(false);
            }
        }
        catch
        {
            // 工具中途断开等异常不影响服务端继续监听
        }
    }

    private static ToolRegistration? Parse(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;

            if (!root.TryGetProperty("cmd", out var cmdEl)
                || !string.Equals(cmdEl.GetString(), "register", StringComparison.OrdinalIgnoreCase))
                return null;

            string id = Str(root, "id");
            if (string.IsNullOrWhiteSpace(id))
                return null;

            var actions = new List<ToolAction>();
            if (root.TryGetProperty("actions", out var actEl) && actEl.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement a in actEl.EnumerateArray())
                {
                    string label = Str(a, "label");
                    string cmd = Str(a, "cmd");
                    if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(cmd))
                        continue;

                    Dictionary<string, string>? args = null;
                    if (a.TryGetProperty("args", out var argsEl) && argsEl.ValueKind == JsonValueKind.Object)
                    {
                        args = new Dictionary<string, string>();
                        foreach (JsonProperty p in argsEl.EnumerateObject())
                            args[p.Name] = p.Value.ValueKind == JsonValueKind.String
                                ? p.Value.GetString() ?? ""
                                : p.Value.ToString();
                    }

                    actions.Add(new ToolAction { Label = label, Cmd = cmd, Args = args });
                }
            }

            return new ToolRegistration
            {
                Id = id.Trim(),
                Name = Str(root, "name"),
                Subtitle = Str(root, "subtitle"),
                ExePath = Str(root, "exePath"),
                PipeName = Str(root, "pipeName"),
                RunValueName = Str(root, "runValueName"),
                Version = Str(root, "version"),
                Actions = actions
            };
        }
        catch
        {
            return null;
        }
    }

    private static string Str(JsonElement el, string name)
        => el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? ""
            : "";

    private static string Reply(bool ok, string detail)
        => JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["ok"] = ok,
            ["state"] = ok ? "running" : "error",
            ["detail"] = detail,
            ["ver"] = 1
        });

    public void Dispose()
    {
        try { _cts.Cancel(); } catch { }
        _cts.Dispose();
    }
}
