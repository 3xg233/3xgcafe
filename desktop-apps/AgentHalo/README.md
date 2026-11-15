# AGENT HALO — 3xgcafe-Agent

桌面左上角的悬浮仪表：把 DeepSeek Harness 每一步的真实状态，做成一块像贾维斯那种「反应堆」式的圆盘。

```
┌ ─────────────────────────────── ┐
  ▪ AGENT HALO            ▪ ▪ ▪
  ───────────────────────────────
        ◜ 外圈刻度 / 编织块 / 彗尾 ◟
       ╱   节点轨：每个工具一个菱形      ╲
      │    pwsh ×163   read_image ×47   │
      │        STEP 48  TURN 09/09      │
      │        TOOL · PWSH              │
      ╲   事件脉冲从外圈往里收           ╱
        ◟                            ◞
      TOK/S 204        CTX 30.4%
      LLM 64%          REQ 339
  ───────────────────────────────
   ◠204    ◠30.4%   ◠64%    ◠339
   TOK/S   CONTEXT  LLM     REQ
  ───────────────────────────────
  NOW                      STEP 48 · 3s AGO
  pwsh                          1.1k TOK
  » 这一轮用户说了什么
  ───────────────────────────────
  2429 read_image +img 393t  ✧  2433 assistant …
  ───────────────────────────────
  ▪ TOOL 3S              ¥2.63 · ¥44.78
└ ─────────────────────────────── ┘
```

## 配色

- **空闲 / 任务完成** → 白色（`#E8E8E8`）
- **正在工作**（THINKING / TOOL）→ 荧光黄（`#DFFF32`）

光环弧、节点、四环仪表、NOW 区的工具名、状态点、ticker 高亮全部跟着这一个值切换。

## 各块数据从哪来

| 区块 | 来源 |
| --- | --- |
| 中心 STEP / TURN | `sessionStats.openStep` + `turnOutline.turns` 数量 |
| 状态词 | `sessionStats.pendingCalls` 非空 → `TOOL · 工具名`，否则 `THINKING`；30 秒无写入 → `IDLE` |
| 节点轨 | `contextActivity.days[今天].tools`，按调用次数取前 8 个，菱形大小/亮度跟着次数 |
| 事件脉冲 | 新上下文事件（`contextTimeline.surface[]`）出现时，从该工具节点位置向内发射 |
| 四角读数 | TOK/S、CTX 占用、LLM 时间占比、今日请求数 |
| NOW | 最近一条工具 + 本次 token + `turnOutline` 里你这轮的原话 |
| ticker | 最近 8 条事件拼成一条滚动带 |

## 运行

```powershell
.\out\3xgcafe-Agent.exe
```

- 左键拖动，右键菜单，`Ctrl+Alt+H` 显示/隐藏
- 菜单：窗口置顶、开机自启、透明度五档、复位到左上角、隐藏、退出
- 位置和设置存 `%APPDATA%\3xgcafe\Agent\settings.json`

窗口宽 520 DIP，高度 = `工作区高度 - 16`，自动贴在任务栏上沿；换显示器会重算。

## 生态接入（3xgcafe Console）

| 指令 | 响应 |
| --- | --- |
| `status` | `{"ok":true,"state":"running","detail":"T9 STEP 48 · pwsh · 204 tok/s","ver":1}` |
| `show` | 显示窗口 |
| `hide` | 隐藏窗口（state 变 paused） |
| `quit` | 退出 |
| 其它 | `{"ok":false,"state":"error","detail":"未知指令 …"}` |

启动时向 `3xgcafe-Console-Registry` 发 register 报文（Id=`Agent`，Pipe=`3xgcafe-Agent`，自启值名 `3xgcafe-Agent`，QuickActions：唤起/隐藏）。面板在跑时要重启一次本工具，ExePath 才会更新。

## 编译

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

用系统自带 `csc.exe`（.NET Framework 4.8 / C# 5），**不需要 .NET SDK**。

注意三点：

1. `build.ps1` 必须保持 **纯 ASCII**（Windows PowerShell 5.1 按 GBK 读脚本）
2. 源码用 `/codepage:65001` 指定 UTF-8
3. 必须带 `/win32manifest:src\app.manifest`（PerMonitorV2），否则 150% 缩放下 `SystemParameters.WorkArea` 会按设备像素计算，窗口高度会溢出屏幕

离屏渲染预览：

```powershell
.\out\3xgcafe-Agent.exe --render .\preview.png 2 backdrop
```

## 文件

```
src\Program.cs      入口 / 单实例 / --render 离屏渲染 / --diag 尺寸诊断
src\HudWindow.cs    窗口、布局、菜单、热键、定时器
src\HaloView.cs     光环：刻度、编织块、彗尾、节点轨、脉冲、四角读数
src\GaugeStrip.cs   底部四个环形仪表
src\Model.cs        会话快照读取与解析
src\Json.cs         极小 JSON 解析器
src\Ipc.cs          命名管道状态通道 + 注册
src\AssemblyInfo.cs 版本资源（面板靠它识别）
src\app.manifest    PerMonitorV2 DPI 感知
```

## 已知限制

- 只读 DSH 会话投影缓存（v7 格式），格式变了要改 `Model.cs`
- `contextTimeline` 里没有工具参数，所以 NOW 只能显示工具名，显示不出 `read xxx.cs`
- 事件脉冲与节点亮度是「已发生」的事实，不预测正在执行的那一步