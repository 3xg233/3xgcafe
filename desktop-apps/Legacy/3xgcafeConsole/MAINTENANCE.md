# 3xgcafe Console 维护手册

> 面向后续维护者（含 AI 助手）。用户说明见 [README.md](README.md)。

## 定位

第 5 个桌面工具：**统一管理面板**。用「进程级托管 + 命名管道状态通道」两层机制管理其余四个工具，
不改变各工具相互独立的前提（不共享代码、不互相引用）。

## 架构

```
3xgcafeConsole/
  App.xaml / App.xaml.cs        # 单实例 + 工业风控件样式（ConsoleButton / ConsoleAccentButton）
  MainWindow.xaml / .cs         # 无边框自绘标题栏 + 卡片宿主 WrapPanel + 底栏 + 自检/自愈入口
  AddToolWindow.xaml / .cs      # 添加工具对话框（返回 ToolDefinition）
  ToolDefinition.cs             # 工具定义模型 + tools.json 读写 + 默认配置 + 路径自愈 + 合并扫描结果
  Ecosystem.cs                  # 生态约定常量 + exe 版本信息探测（ToolProbe）
  RegistryServer.cs             # 「工具主动注册」服务端（常驻监听 3xgcafe-Console-Registry）
  PipeClient.cs                 # 命名管道客户端（一条请求一条响应）
  ECOSYSTEM.md                  # 第三方接入规范（对外文档）
  app.manifest / nuget.config / README.md / MAINTENANCE.md
```

### 两层机制

1. **进程级**：`Process.GetProcessesByName(<exe 名>)` 判断存活；`Process.Start` 启动；
   停止时先发 `quit` 指令，900ms 后仍在则 `Kill()`。
   附带信息：PID、`WorkingSet64`（内存 MB）、`StartTime`（已运行时长）。
2. **状态通道**：命名管道 `3xgcafe-<工具Id>`，一行 JSON 请求 → 一行 JSON 响应，**连接用完即断**。

### 协议（ver 1）

请求：`{"cmd":"status"}` / `{"cmd":"pause","minutes":30}`

响应：
```json
{ "ok": true, "state": "running", "detail": "保护中，3 分 41 秒 后锁定",
  "ver": 1, "data": { "paused": "0", "locked": "0" } }
```

- `state` 约定值：`running` / `paused` / `locked` / `stopping` / `error`
  （面板只对 `locked` 做特殊处理——停止需二次确认；`paused` 显示为黄色）
- `data` 为可选的字符串键值对，供将来扩展（面板当前用于自启态等）
- 工具侧实现见各工具 `Ipc/ToolIpcServer.cs`（同源文件复制，仅命名空间不同）

### 各工具已实现的指令

| 工具 | 状态 detail | 指令 |
|---|---|---|
| MiniMonitor | `CPU x% · 内存 y% · z°C` | `show`、`toggle_topmost`、`quit` |
| SpotlightLauncher | `索引 N 项 · 剪贴板 M 条` | `show`、`settings`、`quit` |
| WallpaperPure | `桌面图标：显示中/已隐藏 · 任务栏：自动隐藏/常显` | `toggle_icons`、`show_icons`、`hide_icons`、`toggle_taskbar`、`hide_taskbar`、`show_taskbar`、`quit` |
| ScreenGuard | 保护中倒计时 / 已暂停 / 已锁定 | `lock`、`pause`(minutes)、`resume`、`settings`、`quit` |

## 生态接入机制（v2.1）

除「手工添加」外，面板还有两条自动化的接入路径，共同覆盖**程序移动**与**第三方开发**场景。

### 1. 目录扫描（面板 → 工具）

`ToolProbe.Probe(exePath)` 读取 exe 的**文件版本信息**：

- `ProductName` 以 `3xgcafe` 开头 → 判定为生态工具（**这是唯一的生态标识**）
- Id 派生优先级：文件名 `3xgcafe-<Id>.exe` → `ProductName` 去掉 `3xgcafe` 前缀
- 副标题取 `FileDescription`，剥掉 `3xgcafe 系列 · ` 前缀
- 名为 `Console` 的（面板自身）会被排除

`ToolConfigStore.ScanAndMerge(cfg)` 扫描 `EffectiveScanFolders(cfg)`（含一级子目录），
把识别结果经 `Merge` 并入配置。触发时机：面板启动、点「扫描工具」。

> 工具**不需要正在运行**也能被发现 —— 靠的是 exe 的版本资源，不是 IPC。

### 2. 主动注册（工具 → 面板）

`RegistryServer` 常驻监听 `3xgcafe-Console-Registry`，工具侧用
`Ipc/ConsoleRegistrar.cs`（四个工具同源复制）在启动时发一行 JSON 自报家门。
面板收到后调 `Merge`，从而：

- **位置自愈**：工具被移动后从新位置启动 → 卡片 `exePath` 自动指向新路径
- **元数据补全**：第三方工具的名称 / 副标题 / 快捷指令由工具自己声明，面板无需硬编码

> 注册是**只增不减**的合并：`Merge` 按 `cmd` 去重追加快捷操作，内置工具的显示名不被覆盖。

### 3. 启动自检与修复（`MainWindow.HealAutoStartEntries`）

面板每次启动都会跑一遍，修复「程序移动 / 目录整理」留下的烂摊子：

| 步骤 | 行为 |
|---|---|
| 0 | 面板自身自启项路径不对 → 改写为当前路径 |
| 1 | 在册工具：自启项已启用但路径 ≠ 当前 `exePath` → 改写为当前路径 |
| 2 | 值名含 `3xgcafe` 的条目，或历史旧值名（`MiniMonitor`/`SpotlightLauncher`/`WallpaperPure`/`ScreenGuard`/`3xgcafeConsole`）：**指向的文件不存在 → 删除** |

配套的 `ToolConfigStore.HealPaths` 在 `Load()` 里修正失效的 `exePath`
（先按原文件名、再按 `3xgcafe-<Id>.exe` 约定在扫描目录里找）。

> **设计取舍**：这些修复放在面板里而不是各工具里，因为面板是「全集」视角，
> 能一次修好所有工具；工具侧只保留各自的自启项自愈（`AutoStart.HealPath()`）。

## 给新工具接入（第三方）

**规范见 [ECOSYSTEM.md](ECOSYSTEM.md)** —— 命名约定、状态通道协议、主动注册报文、
自启与数据目录约定、C# 参考实现、验收自测清单都在那里。

最简路径（只做命名 + 版本信息，零 IPC）：

```xml
<AssemblyName>3xgcafe-MyTool</AssemblyName>
<Product>3xgcafe MyTool</Product>
<Description>3xgcafe 系列 · 一句话说明</Description>
```

放进扫描目录即可被面板发现（仅有启停 / 自启，无实时状态）。

要获得完整能力（状态、快捷指令、设置按钮），再补两件事：

1. 复制任一工具的 `Ipc/ToolIpcServer.cs` 到新工具，改命名空间，实现 `status` / `quit`（+ 需要的指令）
2. 复制 `Ipc/ConsoleRegistrar.cs`，在 `App.OnStartup` 末尾 `ConsoleRegistrar.Announce("MyTool", ("打开","show"));`
3. 加自启项自愈：`App` 启动时调用 `AutoStart.HealPath()`（见 WallpaperPure / ScreenGuard 的实现）

## 工具设置按钮（settings 指令）

- 面板在每张工具卡片上渲染 `quickActions` 里的按钮，数据来源是 `%APPDATA%\3xgcafe\Console\tools.json`。
- **约定**：若某工具自带设置界面，就实现 IPC 指令 `settings`（在 UI 线程打开其设置窗口），并在该工具的快速操作里加 `{ "label": "设置", "cmd": "settings" }`。
- 目前支持：`Guard`（打开设置窗口）、`Spotlight`（打开扫描路径管理对话框）。
- 内置工具的默认快捷操作会在加载配置时自动补齐（`ToolConfigStore.MergeBuiltInActions`，按 Id 匹配、只增不减），因此**老 `tools.json` 无需手动重建**就能出现新按钮；用户自行添加的工具不受影响。

## 关键坑

0. **没有 `StartupUri` 就必须在 `OnStartup` 里手动 `new MainWindow()`**：
   本项目的 `App.xaml` 只声明了 `ShutdownMode="OnMainWindowClose"`，没有 `StartupUri`。
   若忘记创建窗口，进程会正常启动、常驻，但**界面上什么都不出现**（看起来像"启动了没反应"，实为无窗口可显示）。
   四个小工具也是同样的显式创建模式，保持一致。
1. **管道处理在后台线程**：涉及 WPF 控件的操作必须 `Dispatcher.BeginInvoke`（各工具已按此写）。
2. **不要用长连接**：面板轮询频率高（1.5s × N 工具），长连接会带来状态机与超时清理的复杂度；
   一请求一连接最省心，管道不再存在（工具退出）时直接 `catch` 返回 null。
3. **超时必须给**：`ConnectAsync` 与读取响应都要限时，否则工具卡住会拖慢整个轮询周期
   （面板：连接 700ms / 指令 1500ms）。
4. **托盘类工具没有主窗口**：`CloseMainWindow()` 无效，停止只能靠通道 `quit` 或 `Kill()`
   （这也是一开始就设计通道的原因）。
5. **ScreenGuard 锁定状态是危险的停止目标**：锁定中被杀 = 直接解锁。面板必须在
   `state == "locked"` 时禁止一键停止（当前为二次确认）。改动此处需格外谨慎。
6. **静态资源用 `FindResource`**：卡片是代码构建的，样式需 `(Style)FindResource("ConsoleButton")`。
7. **`Polygon` 切角**：卡片右上角"缺角"是用背景色三角覆盖实现的（`Fill=BgBrush`），
   不是几何裁切——改卡片背景色时必须同步改这个填充色。
8. **注册表自启值名**：默认取 `id`（与各工具自己写入的值名一致），否则会出现"面板显示未自启、
   工具自己却已自启"的分裂状态；换 `RunValueName` 时确认与工具一致。
9. **编译**：本机需先 `export APPDATA / ProgramFiles / TEMP / TMP` 等环境变量再 `dotnet publish`
   （否则 restore 报 `path1` 为空），两套产物沿用仓库统一命令。
10. **`Application.MainWindow` 会遮蔽同名类型**：在 `App` 里写 `MainWindow.HealAutoStartPath()`
    会被解析成 `this.MainWindow`（类型是 `Window`）→ `CS1061`。**必须写全名**
    `MiniMonitor.MainWindow.HealAutoStartPath()`。
11. **注册表批量操作要"单条兜底"**：`GetValueNames()` 返回快照、遍历时删除是安全的，
    但每条的 `SetValue` / `DeleteValue` 都要各自 `try` —— 一条失败若冒泡到外层 `catch`，
    会让**后面所有条目都不再处理**（本次排查时就遇到"只修好前两条"的现象）。
12. **单文件 exe 首次启动要解压**：自包含单文件首次运行需把原生库解压到 `%TEMP%\.net\`，
    前几秒业务逻辑还没跑完。调试自检逻辑时别启动后立刻读结果，会误判成"没生效"。
13. **从 bash 启动 GUI 程序会被会话回收**：`./app.exe &` / `( ./app.exe & )` 在命令结束时
    会被连带终止（自检跑到一半就没了）。要长期运行得用 detached 方式（`Start-Process`）。

## 命名与隔离（v2.0）

3xgcafe 系列统一命名后，本工具的对外标识与运行环境标识：

| 项目 | 取值 |
|------|------|
| 显示名 | `3xgcafe Console` |
| 程序集 / exe 名 | `3xgcafe-Console`（`3xgcafe-Console.exe`） |
| 注册表自启值名 | `3xgcafe-Console` |
| 单实例互斥名 | `Local\3xgcafe-Console_SingleInstance` |
| 配置目录 | `%APPDATA%\3xgcafe\Console\tools.json` |
| 便携版默认目录 | `桌面\3xgcafe\desktop-apps\便携版\` |
| 工程目录 / 命名空间 | 保持 `3xgcafeConsole` / `ThreeXGCafeConsole`（仅内部标识，不改） |

> 工具清单里的 `exePath` / `pipeName` / `runValueName` 均按 `3xgcafe-<工具Id>` 约定生成（如 Id 为 `Monitor` → `3xgcafe-Monitor.exe` / `3xgcafe-Monitor`）。
> ⚠️ 旧的 `%APPDATA%\3xgcafeConsole\tools.json` **不会自动迁移**；新版首次运行会在新目录重建默认清单。若曾自定义过工具条目，请手动复制过去。


## 交付

- 绿色版 `dist-portable/3xgcafe-Console.exe` → 同步到 `桌面\3xgcafe\desktop-apps\便携版\`
- 开发版 `dist/`（framework-dependent，附 DEV_ONLY.txt）
