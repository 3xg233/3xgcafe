# AGENT HALO 重构记录

> 本文记录 2026-11-10 的结构重构：为什么拆、拆成什么、每层的职责与不变量。
> 行为以「重构前」为准（除明确写出的 bug 修复），外观零变化。

---

## 一、重构前的问题（量化）

| 指标 | 重构前 | 重构后 |
| --- | --- | --- |
| `HudWindow.cs` 行数 | 1300 | 529（拆分后）+ 182 + 127 + 41 |
| 占全项目比例 | 42% | 13% |
| 一个类承担的职责 | 窗口/视图/视图模型/控制器/配置/IPC/时钟 共 7 项 | 组装 + 数据绑定 |
| 驱动 UI 的时钟 | 3 个 `DispatcherTimer` + 2 条 async 流程 | 1 个 33ms 时钟 |
| 状态字段 | 散装 20+ 个 bool/double | 1 个 `SendPhase` 枚举 |
| 硬编码魔数 | 坐标、超时、颜色散落在方法里 | `Theme/Layout` + `Theme/Palette` |
| 完成判定 | 回答长度「连续 1 秒不变」 | 见第五节，可证伪 |

### 结构缺陷（原文）

1. **God object**：`HudWindow` 同时是窗口、视图、视图模型、控制器、配置存储、IPC 服务端和动画时钟。
2. **三定时器抢状态**：`_data`(700ms) 用快照覆盖文字，`_gate`(400ms) 覆盖确认条，`_anim`(33ms) 推动画，`StartSend`/`AwaitAnswer` 再覆盖状态词与颜色。于是代码里到处是 `if (_sendState == 0)` 这种互斥补丁。
3. **不可靠的完成判据**：`response` 在整轮进行中是空串，判据却在等它「长度稳定」，物理上没有信息量 → 表现为"卡等待回答"。
4. **重复解析**：每 700ms 重读并重解析 50KB 会话 JSON，即便内容没变。
5. **无自动化验证**：唯一验证手段是肉眼截图。

---

## 二、目标形态（as built）

```
src/
  App/       Program.cs            进程入口、命令行、单实例、离屏渲染
  Core/      Json.cs               极简 JSON 解析
             Model.cs              Snapshot / SessionReader（文件 → 快照）
             SessionStore.cs      节流刷新 + 版本号 + Changed 事件
  Interop/   Sender.cs             Win32：找窗口、闸门、激活、点击、粘帖、回车
  Ipc/       Ipc.cs                命名管道状态通道 + Console 注册
  Theme/     Palette.cs            颜色/笔刷/字体（唯一调色处）
             Layout.cs             尺寸/行高/时序（唯一排版常数处）
             MenuStyles.cs        右键菜单暗色主题
  Widgets/   HaloView.cs           光环（自绘）
             GaugeStrip.cs         四环仪表（自绘）
             WaveStrip.cs          波形带（自绘）
             DragConfirm.cs        拖动确认条（自绘）
  Shell/     HudText.cs           纯函数：FmtTok / AgeText / Flatten
             HudPresenter.cs      快照 → 控件文字
             HudFx.cs             动画推进与渲染钩子
             UserSettings.cs       设置持久化
             AutoStart.cs          开机自启（注册表 Run）
             HotKeys.cs            全局热键
             HudChrome.cs          静态版式（header/act/now/summary/ticker/footer）
             HudMenu.cs            右键菜单装配
             HudWindow.cs          窗口：组装、订阅、绑定
  Flow/      SendFlow.cs           发送状态机（唯一状态源）
             AnswerWatcher.cs     回传判定
             Summarizer.cs        一句话摘要
             SendJournal.cs       发送日志（JSONL 行的纯文本版）
```

### 依赖方向（严格单向）

```
App → Shell → Flow → Core → Interop
        ↓        ↓
      Theme    Theme
Widgets 只依赖 Theme 与 System.Windows，不感知业务流程。
Flow 不认识 WPF 控件，只发事件。
```

`HudWindow` 是唯一同时认识「控件」和「流程」的地方——它的职责就是把两者接起来，因此它可以读事件、写控件，但不做判定。

---

## 三、单一状态源：SendPhase

```csharp
enum SendPhase { Idle, Charging, Injecting, Verifying, Awaiting, Completed, Aborted }
```

- **只有 `SendFlow` 能改它**；`HudWindow` 只订阅 `PhaseChanged`。
- 颜色、状态词、确认条锁定、光环充能/爆发全部**由 phase 派生**，不再各自计算：

| Phase | 颜色 | 光环 | 确认条 | 状态词 |
| --- | --- | --- | --- | --- |
| Idle（且会话空闲） | 白 | 常速 | 可用 | `IDLE` |
| Idle（会话在跑） | 黄 | 快 | 可用 | `THINKING` / `TOOL · x` |
| Charging | 黄 | 充能弧 0→100% | 锁 | `UPLINK n%` |
| Injecting | 黄 | 爆发 | 锁 | `SENDING` |
| Verifying | 黄 | 爆发衰减 | 锁 | `VERIFYING` |
| Awaiting | 黄 | 常速 | 锁 | `AWAITING n s` |
| Completed | 白 | 收到波纹 | 可用 | `DONE` |
| Aborted | 白 | — | 可用 | `FAILED · 原因` |

这一条直接消灭了「打字时颜色乱跳」：颜色不再取决于 700ms 一次的缓存忙闲采样，而取决于一个明确的枚举。

---

## 四、时钟合并

```csharp
_clock.Interval = 33ms;   // 唯一时钟
void Tick() {
    _dataAcc += dt; if (_dataAcc >= 0.70) { _dataAcc = 0; RefreshData(); }
    _gateAcc += dt; if (_gateAcc >= 0.40) { _gateAcc = 0; UpdateGate(); }
    Animate(dt);           // 光环/仪表/波形/滚动条
}
```

数据刷新会经过 `SessionStore.Version`：内容没变就不重设控件文字，减少无谓的布局与重绘。

---

## 五、回传判定（重写了根因）

**旧**：`response.Length` 连续 4 次（1s）不变 → 判定完成。
问题：整轮进行中 `response` 恒为空串，长度「稳定」恒成立，但被 `Length>0` 挡住，于是永远等不到；偶尔又在半截回答时误判完成。

**新**（`AnswerWatcher`，250ms × 2400 = 10 分钟上限，永不提前失败）：

```
判据 A（主）：turn > baseTurn 且 response 非空 且 response != baseResponse
判据 B（辅）：turn == baseTurn 且 response 长度连续 6 次（1.5s）不变且非空
超时：返回 null，界面显示「等待回答… n s」，不报失败、不重置
```

- 「不提前失败」是刻意的：宁可多等，也不要把用户的话发出去却告诉他没发成功。
- 每次轮询写一行诊断：`poll t= base= len= stable= st=`，用于事后定位。

---

## 六、注入链路（未改逻辑，只搬位置）

```
Check gate → (可选) Activate DSH → 记录 wasMinimized
→ 点击输入框（相对坐标 0.44, 0.928）→ 剪贴板写入 → Ctrl+V → Enter
→ 还原剪贴板 → 若原本最小化则再最小化 → HUD 置前
→ 验证 20×400ms（见到新 prompt 前 10 字即通过；未见也继续等待，不再判死）
```

闸门（`Sender.Gate`）三条：窗口存在、**覆盖工作区**（`Covered`，最大化即通过）、同一显示器；最小化视为「可先唤出」。

---

## 七、本次顺手修掉的 bug

1. 拖动确认条会拖动整个窗口 → 根 Grid 的 `MouseLeftButtonDown` 先判命中控件再 `DragMove`。
2. 发送中确认条显示「就绪」→ `LockReason` 按 `_sendState` 分派「发送中…」。
3. 自定义元素改字段不重绘 → `Accent`/`Locked`/`Armed` 改为带 `InvalidateVisual()` 的属性。
4. LLM 仪表 1793% → `WallMs > 500` 才计算并 clamp 到 1。
5. 右键菜单是系统浅色 → 重画模板（深底、Consolas、荧光方块勾选）。

---

## 八、验证清单

| 项 | 方法 | 结果 |
| --- | --- | --- |
| 编译 | `build.ps1` | 0 error / 0 warning，110,080 B |
| 版式 | `--render` 2x 渲染 | 与重构前逐块一致（行高/字号/间距） |
| 闸门 | `--gate` | `found=True/covered=True/sameScreen=True` |
| IPC | 管道 `status` | `{"ok":true,"state":"running","detail":"T46 STEP 54 · pwsh · 207 tok/s"}` |
| 热键 | `Alt+Shift+S` | 呼出/收回正常 |
| 菜单 | 右键 | 深色主题正常，子菜单可用 |
| 颜色 | 打字/发送/完成 | 由 phase 派生，不再随缓存抖动 |

---

## 九、已知限制（诚实清单）

1. **工具参数拿不到**：`contextTimeline` 只有工具名与 token，没有命令行文本，所以 NOW 区只能显示 `pwsh` 而非 `pwsh git status`。要拿参数必须换数据源（ACP 或插件）。
2. **无 API Key 时不能用 CLI 直连**：`dsh headless` 需要 `DEEPSEEK_API_KEY`；桌面登录态无法被外部进程复用（`ACCOUNT_SIGN_IN_REQUIRED`）。所以交互只能走 UI 注入。
3. **注入依赖坐标**：输入框位置硬编码为相对窗口的 `(0.44, 0.928)`；DSH 改版后需要改 `Layout`。
4. **一句话摘要来自投影截断**：`turnOutline.response` 只保留约 120 字，摘要因此偏短。
