# 3xgcafe 生态接入规范

面向**第三方开发者**：只要遵循本文档，你写的小工具就能被 3xgcafe Console 自动识别、
出现在面板卡片上，并支持启停、开机自启、实时状态与快捷指令 —— 无需改动面板代码，
也无需用户手工配置。

> 规范版本：**v1**（2026-10）。文中所有名称、字段、协议一旦发布即保持向后兼容；
> 新增能力只会以「可选字段 / 新增指令」的方式出现。

---

## 1. 三分钟接入清单

| # | 要做的事 | 必须？ |
|---|---------|--------|
| 1 | exe 的**产品名称**以 `3xgcafe` 开头 | **必须**（这是生态标识） |
| 2 | exe 命名为 `3xgcafe-<工具Id>.exe` | **必须** |
| 3 | 实现**状态通道**（命名管道服务端，响应 `status` / `quit`） | 可选，但强烈建议 |
| 4 | 启动时**主动注册**（连 `3xgcafe-Console-Registry`） | 可选，建议（让面板立刻认出新工具） |
| 5 | 自启项用 `3xgcafe-<工具Id>` 作为注册表值名 | 可选 |
| 6 | 数据放 `%APPDATA%\3xgcafe\<工具Id>\` | 可选，建议 |

**只做 1、2 两条**，面板就能「扫描目录」发现你、并支持启动 / 停止 / 重启 / 开机自启。

---

## 2. 命名约定

设你的工具叫 `MyTool`：

| 项目 | 取值 | 说明 |
|------|------|------|
| 工具 Id | `MyTool` | 生态内唯一，建议 PascalCase 单词 |
| 显示名 | `3xgcafe MyTool` | 出现在面板卡片标题；**必须**以 `3xgcafe` 开头 |
| 可执行文件 | `3xgcafe-MyTool.exe` | 同一目录下不要有同 Id 的另一个 exe |
| 状态通道 | `3xgcafe-MyTool` | 命名管道名 |
| 自启注册表值名 | `3xgcafe-MyTool` | `HKCU\...\CurrentVersion\Run` |
| 数据目录 | `%APPDATA%\3xgcafe\MyTool\` | 与其它工具隔离 |
| 版本号 | `2.0.0` 起的 SemVer | 写入 exe 的文件版本 |

**不要**占用以下保留名称：`Console`（面板自身）、`3xgcafe-Console-Registry`（注册通道）。

### 在 .csproj 里设置

```xml
<PropertyGroup>
  <AssemblyName>3xgcafe-MyTool</AssemblyName>
  <Version>1.0.0</Version>
  <FileVersion>1.0.0</FileVersion>
  <Company>3xgcafe</Company>
  <!-- 产品名 = 生态标识 + 面板卡片标题 -->
  <Product>3xgcafe MyTool</Product>
  <!-- 产品描述 = 面板卡片副标题（"3xgcafe 系列 · " 前缀会被自动去掉） -->
  <Description>3xgcafe 系列 · 一句话说明你的工具</Description>
</PropertyGroup>
```

这四个属性会被编译进 exe 的版本资源，面板**正是靠它们识别工具**，所以必须设置。

---

## 3. 状态通道（IPC 协议 v1）

### 3.1 传输约定

- 命名管道，管道名 = `3xgcafe-<工具Id>`
- 方向 `InOut`，字节模式
- **一行 JSON 请求 → 一行 JSON 响应**，UTF-8（无 BOM）
- **一请求一连接**：面板每次查询都会新建连接、拿到响应后立即断开；
  你的服务端处理完一条请求就应关闭该连接（用 `using` 即可）

### 3.2 请求

```json
{"cmd":"status"}
{"cmd":"pause","minutes":"30"}
```

- `cmd`：指令名（字符串）
- 其余字段为字符串形式的参数（面板会把数字也转成字符串）

### 3.3 响应

```json
{"ok":true,"state":"running","detail":"CPU 12% · 内存 60%","ver":1,"data":{"cpu":"12"}}
```

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| `ok` | bool | ✔ | 指令是否成功 |
| `state` | string | ✔ | `running` / `paused` / `locked` / `stopping` / `error` |
| `detail` | string | ✔ | 卡片上显示的实时信息（一行，简短） |
| `ver` | number | ✔ | 协议版本，固定 `1` |
| `data` | object | ✗ | 结构化状态（值建议用字符串），供后续扩展 |

`state` 语义：

- `running` —— 正常工作（卡片绿灯）
- `paused` —— 临时停用（卡片黄灯，例如用户点了「临时关闭监控」）
- `locked` —— 进入受保护状态（卡片黄灯；面板停止该工具前会二次确认）
- `stopping` —— 正在退出
- `error` —— 出错（卡片红灯）

### 3.4 必须实现的指令

| 指令 | 语义 |
|------|------|
| `status` | 返回当前状态（面板每 1.5 秒调用一次，**必须快**，建议 <50 ms） |
| `quit` | 优雅退出（面板点「停止」时优先发这个，900 ms 内没退出才强杀进程） |

### 3.5 建议实现的指令

| 指令 | 语义 |
|------|------|
| `show` | 唤起主界面 |
| `settings` | 打开设置界面（面板会在卡片上自动生成「设置」按钮） |

实现 `settings` 后，务必在**主动注册**时把它写进 `actions`（见 4.2），
面板才会显示对应按钮。

---

## 4. 主动注册

状态通道是「面板问你」，主动注册是「**你告诉面板**」。它解决两个关键场景：

1. **工具被移动到别的目录** —— 面板里的旧路径会失效，你启动时自报新位置，卡片自动修正；
2. **面板当前没开** —— 无所谓，面板下次启动会扫描目录发现你；若你坚持要立即登记，
   可以在面板启动后再注册一次（可选）。

### 4.1 时机

在程序启动流程的末尾（UI 就绪后）调用一次即可。**必须异步 + 短超时**，
面板没运行时要立刻放弃，绝不能拖慢你自己的启动，也不能弹错误。

### 4.2 报文

连接 `3xgcafe-Console-Registry`，发送一行 JSON：

```json
{
  "cmd": "register",
  "ver": 1,
  "id": "MyTool",
  "name": "3xgcafe MyTool",
  "subtitle": "一句话说明",
  "exePath": "C:\\path\\to\\3xgcafe-MyTool.exe",
  "pipeName": "3xgcafe-MyTool",
  "runValueName": "3xgcafe-MyTool",
  "version": "1.0.0",
  "actions": [
    { "label": "唤起", "cmd": "show" },
    { "label": "设置", "cmd": "settings" }
  ]
}
```

- `id` 必填；`exePath` 建议填**当前真实路径**（这是位置自愈的关键）
- `actions[].label` 是按钮文字，`actions[].cmd` 是点按钮时下发给你的指令
- `actions[].args` 可选，形如 `{"minutes":"30"}`，会作为参数一起下发
- 面板按 `cmd` 去重合并，不会重复添加按钮

面板会回一行响应，你可以忽略：

```json
{"ok":true,"state":"running","detail":"已登记 3xgcafe MyTool","ver":1}
```

### 4.3 参考实现（C# / WPF）

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public static class ConsoleRegistrar
{
    private const string RegistryPipe = "3xgcafe-Console-Registry";
    private const int TimeoutMs = 700;

    public static void Announce(string id, params (string Label, string Cmd)[] actions)
        => _ = Task.Run(() => SendAsync(id, actions));

    private static async Task SendAsync(string id, (string Label, string Cmd)[] actions)
    {
        try
        {
            string exe = Environment.ProcessPath ?? "";
            if (!File.Exists(exe)) return;

            FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exe);
            var payload = new Dictionary<string, object>
            {
                ["cmd"] = "register",
                ["ver"] = 1,
                ["id"] = id,
                ["name"] = vi.ProductName ?? "",
                ["subtitle"] = vi.FileDescription ?? "",
                ["exePath"] = exe,
                ["pipeName"] = "3xgcafe-" + id,
                ["runValueName"] = "3xgcafe-" + id,
                ["version"] = vi.FileVersion ?? ""
            };

            if (actions.Length > 0)
            {
                var list = new List<Dictionary<string, string>>();
                foreach (var (label, cmd) in actions)
                    list.Add(new Dictionary<string, string> { ["label"] = label, ["cmd"] = cmd });
                payload["actions"] = list;
            }

            using var client = new NamedPipeClientStream(".", RegistryPipe,
                PipeDirection.InOut, PipeOptions.Asynchronous);
            using var cts = new CancellationTokenSource(TimeoutMs);

            await client.ConnectAsync(TimeoutMs, cts.Token);
            using var writer = new StreamWriter(client, new UTF8Encoding(false), 1024, leaveOpen: true)
            {
                AutoFlush = true
            };
            await writer.WriteLineAsync(JsonSerializer.Serialize(payload));
        }
        catch
        {
            // 面板没运行 / 超时 / 被占用 —— 静默忽略，绝不影响自身启动
        }
    }
}
```

> 其它语言（Python / Go / Node / Rust）只要能连 Windows 命名管道，协议完全一致，同样适用。

---

## 5. 开机自启

- **值名**：`3xgcafe-<工具Id>`
- **位置**：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- **数据**：exe 完整路径（**建议加引号**）

**建议**：程序启动时做一次「路径自愈」——若该值已存在但指向的不是当前 exe
（说明程序被移动过），就把值改写为当前路径。否则用户搬动文件夹后自启会静默失效：

```csharp
internal static void HealPath(string valueName, string runKeyPath)
{
    try
    {
        string exe = Environment.ProcessPath ?? "";
        if (exe.Length == 0) return;

        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true);
        if (key?.GetValue(valueName) is not string current || current.Length == 0)
            return;   // 未启用自启

        if (string.Equals(current.Trim('"'), exe, StringComparison.OrdinalIgnoreCase))
            return;   // 路径正确

        key.SetValue(valueName, "\"" + exe + "\"");
    }
    catch { /* 注册表不可写时忽略 */ }
}
```

即使你不实现自愈，**3xgcafe Console 启动时也会替所有在册工具校正自启路径**。

---

## 6. 面板会自动做的事

遵循本规范后，以下行为由面板负责，你不需要关心：

- **目录扫描**：扫描配置目录（默认是面板所在目录）里的 `*.exe`，读取版本信息识别生态工具并补卡片
- **路径修正**：卡片指向的 exe 不存在时，按文件名在扫描目录里重新定位
- **自启自愈**：校正失效的自启路径、清理指向不存在文件的 `3xgcafe-*` 自启项
- **状态轮询**：每 1.5 秒调用一次 `status`，刷新卡片灯色与文字
- **启停**：优先发 `quit` 优雅退出，超时或没有通道才结束进程
- **安全确认**：处于 `locked` 状态的工具，停止前会弹二次确认

---

## 7. 验收自测

接入后按下面几条自查：

1. **识别**：把 exe 放进面板所在目录，重启面板 → 卡片自动出现
2. **状态**：面板卡片显示绿灯，且文字是你在 `detail` 里给的内容（而非「无通道」）
3. **指令**：点卡片上的按钮，你的程序有正确反应
4. **位置自愈**：把 exe 移到别处、从新位置启动 →
   - 你的自启项路径被修正（若已启用自启）
   - 面板卡片指向新路径
5. **退出**：面板点「停止」→ 你的程序走完清理流程正常退出（而不是被强杀）

---

## 8. 兼容性与版本

- 协议版本号 `ver`：当前为 `1`。面板会忽略自己不认识的**新增字段**，
  因此你可以安全地添加自定义字段。
- 本规范的新增能力只做**增量**：新指令、新字段、新状态值。
  已定义的名称与语义不会变更。
- 面板对未接入的 exe 也不排斥 —— 用户仍可用「添加工具」手工纳入管理。

---

## 9. 参与生态

- 仓库：<https://github.com/3xg233/3xgcafe>
- 许可证：本生态整体采用 **GPL-3.0**
- 若你的工具按本规范接入，欢迎在仓库提 Issue 告知，可加入 README 的生态工具列表。
