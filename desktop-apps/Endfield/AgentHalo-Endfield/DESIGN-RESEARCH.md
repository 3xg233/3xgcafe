# 终末地视觉研究（外部资料核对）

> 目的：把"凭感觉模仿"换成"有出处的对齐"。以下每一条都标注来源，方便回查。

## 一、资料来源

| # | 来源 | 性质 | 用来确认什么 |
|---|---|---|---|
| 1 | [Ark UI · references/recipes.md](https://github.com/Brandon030722/ark-ui-skill/blob/main/references/recipes.md) | 社区设计工程（声明"从公开页面归纳"，非官方） | Endfield 家族配方：调色板、字体、壳层、几何、内容模式、明确禁区 |
| 2 | [Ark UI · references/design-language.md](https://github.com/Brandon030722/ark-ui-skill/blob/main/references/design-language.md) | 同上 | 六条共有语法、排版规则、色彩语义表、几何与动效预算、组件形态 |
| 3 | [Ark UI · references/frontend-evidence.md](https://github.com/Brandon030722/ark-ui-skill/blob/main/references/frontend-evidence.md) | 同上 | 官网真实技术栈（Next.js/CSS Modules/Swiper）、可复用实现模式、**不要抄什么** |
| 4 | [dsh-theme-endfield · design-language.md](https://cdn.jsdelivr.net/npm/dsh-theme-endfield@1.2.7/docs/design-language.md) | 主题插件作者整理 | 与 #1#2 互相印证的令牌与禁用规则 |
| 5 | [icaruszezen.github.io/endfield-ui/design](https://icaruszezen.github.io/endfield-ui/design/) | 社区规范站（39 篇 / 35 图） | 实测色阶与"六原则"的图解化表述 |

官方站点本身只提供成品页面（Next.js 打包产物），**没有公开的设计规范文档**；Hypergryph 也从未发布过 brand book。所以"官方设计物料"这一层，网络上能拿到的是：
- 官网/宣传页的**成品**（可截图、可量色，但不可再分发素材）；
- 社区从成品里反推出来的**规律总结**（#1–#5，质量不错且互相印证）。

结论：够用，但要按"归纳"而不是"引用"来对待。

## 二、Endfield 家族的定位（原文摘要）

> **Field engineering system** — 用于建造、物流、数据工具、工业产品站与高对比技术界面。
> Palette: `#191919`, off-white, signal yellow `#fffa00`; green only for verified/online state.
> Shell: pale vertical rail, icon stack, large segmented image field, **black utility docks**.
> Geometry: rectangular tiles, **long guide lines**, clipped wedges, **very large section numerals**.
> Content: action-first control strips, field codes, timeline/calibration labels, title blocks that overlap media.
> Motion: yellow wipe on load, directional clipped reveals, restrained breathing activity block.
> **Avoid: hazard stripes everywhere, construction-yellow backgrounds behind long text, faux military warnings.**

色彩语义表给的 Endfield 四色：`ink #191919` / `paper #f2f2f0` / `signal #fffa00` / `state #00ffa2`。

## 三、六条共有语法（判断"像不像"的尺子）

1. **舞台 + 仪表**：一块大画面（或大片文字）当舞台，导航/状态/操作/元数据**贴着边缘**当仪表；不是把每个模块都做成卡片。
2. **编辑级层次**：一个超大标题 + 一堆很小的标签/编号/时间戳/双语说明；**中间尺寸的填充要少**。
3. **系统虚构**：控件像这个世界里的操作系统，但仍要对应真实任务。
4. **非对称平衡**：左右或上下明确偏重，用细线、负空间、次级导轨去配平。
5. **受控强调**：绝大多数表面保持中性，**只有一个信号色**承载选中、进度、动作。
6. **分层平面**：深度来自遮罩、裁切、半透明黑、细线、叠加字，不是玻璃卡片。

## 四、我当前实现的偏差（对照上面）

| # | 项目 | 现在做的 | 资料要求 | 严重度 |
|---|---|---|---|---|
| 1 | 底色 | `Back #141414` 深底、白字 | **米白纸是主体**（`#f2f2f0`），墨黑是字；中性面 >75% 面积 | ★★★ 根本性 |
| 2 | 警示斜纹 | 头部右侧常驻 34×6 斜纹 | 明确列为 **Avoid**："hazard stripes everywhere" | ★★★ 反向 |
| 3 | 壳层 | 整块均匀卡片 | **黑色 utility dock**（操作条/状态条用近黑面板）+ 浅色主面 | ★★☆ |
| 4 | 几何 | 只有切角 + 网格 | 还要**长引导线**、**校准刻度数字**、**超大分区编号**、标题块压在图上 | ★★★ 缺失 |
| 5 | 排版 | 全篇 Consolas 等宽 | 展示用窄体大字（紧字距 -.02~-.08em）+ 技术无衬线；微标签大写、字距 +.08~+.18em；数据才用等宽 | ★★☆ |
| 6 | 层次 | 字号集中在 9–16px | 需要**极大（48–96px）与极小（7–8px）并存**，减少中间尺寸 | ★★☆ |
| 7 | 信号色 | 黄用在所有强调处（含装饰） | 只承载"选中/进度/动作"；绿色只给"已验证/在线" | ★☆☆ |
| 8 | 纹理 | 扫描线 + 斜纹 + 等高线 | 一屏 1–2 种；纸纹/点阵/图线二选一 | ★☆☆ |

一句话：**我做成了"深色科幻 HUD"，而终末地是"米白工程图纸 + 黑色操作坞 + 一处信号黄"。**

## 五、按资料重做的方案

### 5.1 颜色（语义化，不再直接用 hex）

```
ink        #191919   正文、细线、刻度、环形结构
ink-60     #191919 60%  次级文字
ink-35     #191919 35%  刻度/网格
paper      #F2F2F0   主面
paper-2    #E6E6E2   分区底（表格条纹、非激活区）
dock       #101010   黑色 utility dock（操作条、底部状态条）
dock-ink   #F2F2F0   dock 上的字
signal     #FFFA00   进度、当前动作、选中
state-on   #00FFA2   仅"已连接/已验证"
state-bad  #F62A2A   仅错误
```

### 5.2 结构（舞台 + 仪表）

```
┌───────────────────────────────┐  paper
│ EF-01  AGENT HALO      03:41  │  ← 标题块：超大编号 + 微标签，1px 墨线
│ ───────────────────────────── │
│                               │
│         ◯  环（墨线）          │  ← 舞台：结构全墨，只有进度是黄
│      46  ← 超大数字 96px       │
│      ├────────── 长引导线 ────┤
│                               │
│ 01 TOK/S  209   02 CTX  81%   │  ← 仪表：编号 + 标签 + 数值，无卡片
│ ───────────────────────────── │
│ ▌向 DSH 发送指令…         ███ │  ← dock：近黑操作条，纸色字
│ ───────────────────────────── │
│ STEP 46 · 4s ago       ¥1.71  │  ← 状态条：微标签，字距 +.12em
└───────────────────────────────┘
```

### 5.3 排版

- 展示数字：窄体、`-0.04em`、`48–96px`（STEP 值、分区编号）。
- 微标签：大写、`+.14em`、`7–8px`、墨 60%。
- 数据值：等宽、`tnum`、`11–13px`。
- 中文：只有任务文本和摘要，正常字距、行高 1.5。

### 5.4 动效

- 交互反馈 180–350ms；分区/摘要出现 500–900ms（clipped wipe 从左侧擦入，不是纯淡入）。
- 环的旋转是"仪表活动"的克制呼吸（1.6–2.4s 周期），不是装饰。

## 六、下一步

1. 换底：`paper` 主面 + `dock` 操作条（这是"像不像"的最大单变量）。
2. 删警示斜纹，改为**一条** 45° 裁切楔形（只用于"当前动作"标记）。
3. 加：分区编号 `01/02/03`、校准刻度数字（0/25/50/75/100）、从中心数字引出的长引导线。
4. 排版分层：数字放大到 48px 以上、微标签加字距。
5. 黄只留在进度与当前动作。

(做完这三步再看像不像；如果偏了，回退路径是把 `Palette` 的 paper/ink 两值换回深色即可。)

---

## 七、实施记录（本轮已做）

| 动作 | 落点 | 结果 |
|---|---|---|
| 换纸 | `Theme/Palette.cs` 全量改写 | `paper #F2F2F0` 主面、`ink #191919` 结构、`dock #101010` 操作坞 |
| 删警示斜纹 | `HudChrome.BuildHeader` | 换成一条只在工作时点亮的信号黄条（`WorkTab`），语义从"装饰"变"状态" |
| 黄的用法 | `HudPresenter.ApplyAccent` | 结构与文字全部走墨；黄只做填充（上下文量条、把手、状态点、工作指示灯） |
| 纸面吃墨补偿 | `HaloView.Paint(a)` | 所有结构色统一 ×1.9 再封顶 255——暗面的低透明度在纸上等于消失 |
| 超大编号 | `HaloView.DrawCenter` | STEP 值改 62px 窄体（Arial Narrow Bold），配 `S T E P` 字距微标签 |
| 长引导线 | `HaloView.DrawCenter` | 数字下方一条 1px 墨线向右延伸至 `R*0.86`，末端加刻度短竖 |
| 分区编号 | `HudChrome` | `01 NOW` / `02 SUMMARY`；副标题改 `EF-01 · DEEPSEEK HARNESS · LIVE` |
| 黑色 utility dock | `HudChrome.BuildAct` | 整条 ACT 变近黑面板；输入框透明、纸色字；拖条改黄块+墨符号 |

回退：`便携版\3xgcafe-Agent-Endfield.dark.bak.exe`（深色版），改名回 `3xgcafe-Agent-Endfield.exe` 即可。