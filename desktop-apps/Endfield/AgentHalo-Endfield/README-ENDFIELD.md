# AGENT HALO · EndfieldVer

`3xgcafe Agent EndfieldVer` — 3xgcafe Agent（DSH 会话光环）的**终末地风格特别版**。
版本 `1.1.0.0`，与标准版 `1.0.0.0` 并存，可同时运行。

---

## 它和老版的区别

### 一、整套配色换成语义令牌

取自《明日方舟：终末地》官网实测值，不是"黑底黄字"的近似：

| 用途 | 令牌 | 值 |
|---|---|---|
| 卡片底 | surface | `#141414` |
| 上层块 | surface-raised | `#1F1F1F` |
| 沉底/悬停 | surface-muted | `#282828` |
| 主文字 | ink | `#FAFAFA` |
| 次级文字 | ink-secondary | `#B3B3B3` |
| 三级文字 | ink-tertiary | `#8A8A8A` |
| 分隔线 | line | `#383838` |
| 强调线 | line-strong | `#626262` |
| 信号黄（进度/状态） | action | `#FFFA00` |
| 按下态 | action-pressed | `#EEEA00` |
| 深档 | action-deep | `#E6DE01` |
| 亮底上的强调字 | signal-ink | `#6B5D00` |
| 量值（波形） | data | `#2A84B4` |
| 失败/危险 | alert | `#F62A2A` |
| 增益 | gain | `#BCE41D` |

规则照抄官方：**黄色只做填充不做亮底上的字**（`#FFFA00` 在白底 1.11:1）；亮底强调用 `#6B5D00`；语义色不当装饰。

### 二、颜色分工

信号黄只表示**进度与状态**（光环、仪表弧、确认条、状态点、NOW 里的工具名）；
量值走 **data 蓝**（底部令牌速率波形）。这一条是终末地"颜色是信号"的直接落地——
同一个界面上，黄=做到哪了，蓝=有多少。

### 三、形状

- **切角底板**：卡片右上、左下各切 16px 一刀，取代普通矩形（`HudChrome.CutRect`）。
- **上下文量条**：原来是绕圈的一段平滑弧（`R+22`，表示上下文占用），现在换成
  **32 格横向分段条**，一格一格数出来，填满部分是信号黄；位置在中心读数下方。
  这是终末地"量值"的核心写法——不是估个大概的弧长，而是数得清的格子。
- **四角括号**：`⌜ ⌝ ⌞ ⌟`，15px，alpha 0.80，比标准版更重。
- **菜单零圆角**：右键菜单整份改深底 `#141414`、1px `#383838` 边框、无圆角、勾选标记为信号黄 `▪`。
- **头部警示斜纹**：45° 黄黑斜纹 34×6 + `ENDFIELD-VER` 微标签，替代原来的三颗方块。

### 四、文字

分节名改 `// NOW`、`// SUMMARY`（英文承担结构，中文承担阅读）；等宽 + 表格数字。

### 五、默认实底

`BgAlpha` 默认 **255**（标准版 236）。纸就是纸，不透；要半透明可在右键菜单「背景浓度」里调。

---

## 独立身份（与标准版并存）

| 项 | 标准版 | EndfieldVer |
|---|---|---|
| exe | `3xgcafe-Agent.exe` | `3xgcafe-Agent-Endfield.exe` |
| 管道 | `3xgcafe-Agent` | `3xgcafe-Agent-Endfield` |
| Id | `Agent` | `Agent-Endfield` |
| 配置 | `%APPDATA%\3xgcafe\Agent\` | `%APPDATA%\3xgcafe\Agent-Endfield\` |
| 互斥量 | `Local\3xgcafe-Agent-Hud` | `Local\3xgcafe-Agent-Endfield-Hud` |
| 产品名 | `3xgcafe Agent` | `3xgcafe Agent EndfieldVer` |
| 版本 | 1.0.0.0 | **1.1.0.0** |

两者可同时运行；热键 `Alt+Shift+S` 先到先得，第二个实例注册失败时用右键菜单或管道 `{"cmd":"show"}`。

---

## 构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
# → out\3xgcafe-Agent-Endfield.exe
```

- 编译器：`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（.NET Framework 4.8，C# 5）
- `build.ps1` 必须纯 ASCII；源码用 `/codepage:65001`
- `System.Xaml` 只能从 GAC 引用
- manifest 走 `/win32manifest:src\app.manifest`（PerMonitorV2，否则 150% 缩放下取到的是设备像素）

## 架构

与标准版完全一致（见 `REFACTOR.md`）：`App / Core / Interop / Ipc / Theme / Widgets / Shell / Flow`，
依赖方向 `App → Shell → Flow → Core → Interop`，`Widgets` 只依赖 `Theme`。
本变体只改了 `Theme\Palette.cs`、`Theme\MenuStyles.cs` 与 `Shell\HudChrome.cs` 的头部/角标/底板，业务逻辑零改动。

## 已知限制

- 等高线底纹做过一版，与扫描线、警示斜纹叠在一起违反"纹理预算（一屏 1–2 种）"，已移除。
- 蓝色波形在极限低速率下接近一条平线，可读性依赖 `data` 色的对比度。
- 其余五个 3xgcafe 工具（Console / Monitor / Guard / Spotlight / Wallpaper）是 `net9.0-windows` 项目，
  本机无 .NET SDK，**尚未做 Endfield 变体**。

## 踩过的坑（写给下一个改它的人）

1. **`Cc(alpha, color)` 的 alpha 是 0..255，不是 0..1。** 量条第一版按 0..1 传，
   结果整条是 1/255 的透明度，画面上完全看不见——渲染正常、无异常、就是没有。
   排查方式：先画一条洋红实心矩形证明方法被调用，再把 `R / cells / cellW / filled` 打到画面上。
2. **改 `HaloView.cs` 别用「按行号删一段」的脚本。** 该文件 400 多行、嵌套深，
   一次误删会留下不配对的括号，`csproj` 层面看不出来，只在你下次编译时报 CS1518。
   正确做法：整体复制一份原文件、在副本上做字符串替换、行数前后对账。
3. **`Path` 与 `IO.Path` 会撞名**，文件里已经 `using IOPath = System.IO.Path`。
4. **PowerShell 的 `[IO.File]::ReadAllText("相对路径")`** 解析到进程工作目录（可能是 workspace 根），
   永远写绝对路径。
