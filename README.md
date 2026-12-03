# 3xgcafe

由 bilibili@3xg233 制作的一些实用工具与网页的集合（部分借助 AI 构建）。

仓库按**形态**分为三个目录：

| 目录 | 内容 | 技术栈 |
|------|------|--------|
| [`desktop-apps/`](desktop-apps/) | 桌面小工具（现行版） | C# / .NET 9 / WPF，仅 Windows |
| [`web-apps/`](web-apps/) | 纯前端网页工具（现行版） | 单个 HTML 文件，无后端 |
| [`legacy/`](legacy/) | 历史归档（3xgcafe Console 建立之前的版本线） | 同上，不再更新 |

各项目**相互独立**，可单独构建与发布。

---

## [desktop-apps](desktop-apps/) —— 桌面小工具

本目录含**两套并存**的实现，详见 [desktop-apps/README.md](desktop-apps/README.md)：

| 子目录 | 是什么 | 版本 | 可执行文件 |
|---|---|---|---|
| [`Legacy/`](desktop-apps/Legacy/) | **通用版** —— 开源主线，标准外观 | v2.0.0 | `3xgcafe-<功能名>.exe` |
| [`Endfield/`](desktop-apps/Endfield/) | **特供版** —— 适配个人桌面外观的定制版 | v2.1.0 | `3xgcafe-<功能名>-Endfield.exe` |

两版的进程名、IPC 通道、开机自启注册表值名、数据目录**全部隔离**，可同时安装共存。
下表列出的是**通用版**；特供版功能一致、外观不同。

工具统一命名为 `3xgcafe` 系列：**显示名** `3xgcafe <功能名>`。前五个为内置工具，
最后一个是按[生态接入规范](desktop-apps/Legacy/3xgcafeConsole/ECOSYSTEM.md)接入的第三方工具。

| 工具 | 可执行文件 | 一句话说明 |
|------|-----------|-----------|
<!-- 特供版：desktop-apps/Endfield/<工具>-Endfield/ -->
| [3xgcafe Monitor](desktop-apps/Legacy/MiniMonitor/) | `3xgcafe-Monitor.exe` | 桌面悬浮性能监控器：CPU / 内存 / 磁盘 / 温度 / 电池 / 网速 |
| [3xgcafe Spotlight](desktop-apps/Legacy/SpotlightLauncher/) | `3xgcafe-Spotlight.exe` | 按热键呼出的聚焦式应用启动器，附带剪贴板历史 |
| [3xgcafe Wallpaper](desktop-apps/Legacy/WallpaperPure/) | `3xgcafe-Wallpaper.exe` | 一键隐藏 / 显示桌面图标与任务栏的小胶囊 |
| [3xgcafe Guard](desktop-apps/Legacy/ScreenGuard/) | `3xgcafe-Guard.exe` | 离开电脑后自动锁定屏幕，需密码解锁 |
| [3xgcafe Console](desktop-apps/Legacy/3xgcafeConsole/) | `3xgcafe-Console.exe` | 统一管理面板：查看状态、启停全部工具 |
| [3xgcafe Agent](desktop-apps/Legacy/AgentHalo/) | `3xgcafe-Agent.exe` | **第三方**：DSH 会话光环，把 DeepSeek Harness 的运行状态做成悬浮仪表 |

> **3xgcafe Agent** 是按[生态接入规范](desktop-apps/Legacy/3xgcafeConsole/ECOSYSTEM.md)接入的**第三方工具**，
> 由 [desktop-apps/Legacy/AgentHalo/](desktop-apps/Legacy/AgentHalo/) 自行维护。
> 技术栈为 .NET Framework 4.8（exe 仅约 110 KB，依赖 Windows 自带运行时，不依赖 .NET 9）。
> 管理面板会自动发现并纳管它，无需任何手工配置 —— 这正是生态机制的一次真实验证。

### 3xgcafe Monitor

半透明深色悬浮小窗，常驻桌面角落，纵向排列**十项指标**——CPU、TMP（ACPI 热区温度）、GPU0 / GPU1、MEM、磁盘 ×2、BAT（电池）、RX / TX（网速）。

- 全局热键 `Ctrl+Alt+M` 显隐窗口；支持**点击穿透**、**五档窗口透明度**、**指标逐项勾选**（窗口高度自适应）
- GPU0 / GPU1 顺序固定（DXGI 枚举物理显卡），磁盘盘符自动检测，多屏与不同 DPI 下自动校验位置
- 左键按住拖动摆放；右击出菜单；常在托盘
- 说明：[README](desktop-apps/Legacy/MiniMonitor/README.md) ｜ 维护手册：[MAINTENANCE](desktop-apps/Legacy/MiniMonitor/MAINTENANCE.md)

### 3xgcafe Spotlight

按下 **`Ctrl + Alt + Space`** 唤起居中的搜索框，输入应用名（支持拼音首字母，如 `wx` → 微信）回车即启动。

- 索引范围：开始菜单、UWP / 商店应用、桌面快捷方式、Program Files、Steam 库、Epic 清单；可**手动添加扫描路径**（「+ 路径」对话框或从资源管理器拖入）
- **剪贴板历史**：窗口内按 `Alt` 切换「软件 / 剪贴板」模式，支持文本与图片，模糊搜索、按时间回溯
- 标题行可拖动窗口，位置自动记忆（`window.json`）；失活自动隐藏，拖拽文件期间豁免
- 说明：[README](desktop-apps/Legacy/SpotlightLauncher/README.md) ｜ 维护手册：[MAINTENANCE](desktop-apps/Legacy/SpotlightLauncher/MAINTENANCE.md)

### 3xgcafe Wallpaper

屏幕上一个小胶囊按钮，点一下隐藏 / 显示桌面所有图标，方便纯净观壁纸。

- **灰色** = 图标显示中，**荧光黄** = 已隐藏；切换带 150 ms 淡入淡出过渡
- 原地单击切换，按住拖动摆放（位置自动记忆），按钮不置顶、不抢焦点
- 隐藏状态在重启电脑 / 重启资源管理器后依然保持；兼容 Wallpaper Engine 等壁纸软件
- 说明：[README](desktop-apps/Legacy/WallpaperPure/README.md) ｜ 维护手册：[MAINTENANCE](desktop-apps/Legacy/WallpaperPure/MAINTENANCE.md)

### 3xgcafe Guard

适合「已设置屏幕常亮」的场景：屏幕不会自动关，但人一走开电脑仍处于敞开状态 —— 本工具补上这道门。

- 无操作达到设定时长（1–180 分钟）即**全屏锁定**，封锁键鼠但**不影响后台程序运行**（下载、渲染、编译照常）
- 锁屏背景为 **DWM 实时毛玻璃**：能看到后方窗口的大致轮廓与运行状态，细节不可辨认
- 密码经 PBKDF2-SHA256 加盐哈希存储；连续输错 3 次开始递增冷却（最长 60 秒）
- **系统睡眠 / 息屏时自动解除防护**，避免唤醒后锁屏界面挡住 Windows 的登录界面；亮屏后防护恢复并重新计时
- 托盘「临时关闭监控」可选 15 / 30 / 60 / 120 分钟，到点自动恢复
- 说明：[README](desktop-apps/Legacy/ScreenGuard/README.md) ｜ 维护手册：[MAINTENANCE](desktop-apps/Legacy/ScreenGuard/MAINTENANCE.md)

### 3xgcafe Console

其余四个工具的统一管理面板，工业科幻风格（深炭底 + 工业黄）。

- **状态总览**：每工具一张卡片，显示运行中 / 已停止 / 已锁定 / 已暂停，顶栏 `0X / 0X online`
- **启停控制**：单卡启动 / 停止 / 重启，底部全部启动 / 全部停止
- **实时状态**：经命名管道 `3xgcafe-<工具Id>` 读取真实业务数据（CPU 占用、锁定倒计时、索引与剪贴板条数、图标显隐……）
- **快捷指令**：卡片上直接下发，含「设置」按钮 —— 一键打开对应工具的设置界面
- **自动发现**：启动时扫描目录，自动识别 3xgcafe 生态工具并补卡片；也可随时点「扫描工具」
- **自我修复**：程序被移动 / 目录被整理后，自动校正卡片路径与开机自启路径，并清理失效的残留自启项
- **生态接入**：生态工具启动时会主动向面板登记自己，第三方工具无需手工配置即可接入
  （接入规范见 **[ECOSYSTEM.md](desktop-apps/Legacy/3xgcafeConsole/ECOSYSTEM.md)**）
- **手工扩展**：底部「添加工具」可把任意 exe 纳入管理，无需改代码（配置见 `%APPDATA%\3xgcafe\Console\tools.json`）
- 说明：[README](desktop-apps/Legacy/3xgcafeConsole/README.md) ｜ 维护手册：[MAINTENANCE](desktop-apps/Legacy/3xgcafeConsole/MAINTENANCE.md)

### 桌面工具的通用约定

- **运行方式**：便携版（绿色单文件）**无需安装 .NET 运行时**，双击即用；框架依赖版需 .NET 9 桌面运行时
  （第三方工具 Agent 例外：依赖系统自带的 .NET Framework 4.8，同样免安装）
- **数据目录**：`%APPDATA%\3xgcafe\<功能名>\`（Monitor / Spotlight / Wallpaper / Guard / Console）
- **开机自启**：写入当前用户注册表 `HKCU\...\Run\3xgcafe-<功能名>`，可在各工具菜单或 Console 面板中勾选
- **互不干扰**：各工具的进程名、单实例互斥量、自启值名、数据目录、IPC 通道均独立
- **可整体搬移**：把便携版文件夹挪到别处后无需重新配置 —— 打开一次面板即会自动校正卡片路径与开机自启路径，
  各工具启动时也会自愈自己的自启项

---

## [web-apps](web-apps/) —— 纯前端网页工具

均为**单个 HTML 文件**，用浏览器打开即可，无需安装、无需后端服务器。数据全部保存在本机浏览器内，不上传任何内容。

### [歌词写作工具 lyrics](web-apps/lyrics/)

面向音乐人的作词辅助工具，两个版本：

- **`lyrics.html`（稳定版）** —— 完全离线，不依赖任何外部资源，断网可用；草稿存于浏览器 `localStorage`
- **`lyricsbeta.html`（V1.6 Developer Beta）** —— 功能最全、更新最快；含**多人实时协作**（房间号 / Peer ID 邀请）、字格编辑、**简谱编辑器**、全曲调号与拍号、谱面外观设置等

说明：[web-apps/lyrics/README.md](web-apps/lyrics/README.md)

### [音频提取工具 audio](web-apps/audio/)

从视频中提取音频，全程在浏览器内通过 **ffmpeg.wasm** 完成，视频文件不会上传到任何服务器。

- 拖拽或点击选择视频，自动读取文件名、大小、时长、分辨率
- 输出格式四选一：**MP3**（128 / 192 / 320 kbps）、**WAV**（无损）、**M4A / AAC**、**原样提取**（零重编码，速度最快）
- 当前为 **`audiobeta.html`（V1.0 Developer Beta）**
- 首次提取需联网下载约 32 MB 的 FFmpeg 核心文件（之后走浏览器缓存）

说明：[web-apps/audio/README.md](web-apps/audio/README.md)

---

## [legacy](legacy/) —— 历史归档

[3xgcafe Console](desktop-apps/Legacy/3xgcafeConsole/) 统一管理面板**建立之前**的版本线，用于与之后引入控制面板的版本相区分，**不再更新**。按形态分为两个子目录：

- **[legacy/desktop/](legacy/desktop/)** —— MiniMonitor、SpotlightLauncher、WallpaperPure（其中前两者已并入 [HydrargyrumLe](https://github.com/HydrargyrumLe) 的改良版），各目录含源码与 `便携版/`
- **[legacy/web/](legacy/web/)** —— lyrics（V1.2 Developer Beta 时期的版本）

详见 [legacy/README.md](legacy/README.md)。

---

## 贡献者

- **3xgcafe** 由 bilibili@3xg233 创建并维护。
- **[HydrargyrumLe](https://github.com/HydrargyrumLe)** 为 MiniMonitor 与 SpotlightLauncher 贡献了改良版本（现分别收录于 3xgcafe Monitor 与 3xgcafe Spotlight）：
  - MiniMonitor —— 窗口隐藏与全局热键、点击穿透、窗口透明度、显示指标自定义、电池与网速监控、GPU 顺序固定、磁盘盘符自动检测、多屏与 DPI 位置校验
  - SpotlightLauncher —— 窗口拖动与位置记忆、手动添加扫描路径、失活自动隐藏优化、应用图标统一

## 许可证

本仓库整体采用 [GPL-3.0](LICENSE)。

## 下载

- 桌面工具的**便携版**（单文件 exe 超过 100 MB，不入库）请到 **[Releases](https://github.com/3xg233/3xgcafe/releases)** 页面获取。
- 网页工具直接打开 `web-apps/` 下对应的 HTML 文件即可，无需安装。
