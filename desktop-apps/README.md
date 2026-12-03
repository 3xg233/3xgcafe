# desktop-apps —— 桌面小工具

本目录同时存放**两套**实现，它们彼此独立、互不干扰：

| 子目录 | 是什么 | 版本 | 生态标识 |
|---|---|---|---|
| **`Endfield/`** | **特供版** —— 适配个人桌面外观（配色 / 圆角 / 字体 / 控件细节）的一套定制版 | v2.1.0 | exe / IPC 管道 / 自启值名 全部带 `-Endfield` 后缀 |
| **`Legacy/`** | **通用版** —— 开源主线，标准外观 | v2.0.0 | `3xgcafe-<功能名>` |

## 两版的关系

| 维度 | 是否隔离 |
|---|---|
| 进程名 / exe 名 | ✅ `3xgcafe-Monitor-Endfield` vs `Monitor-legacy` |
| 单实例互斥量 | ✅ `Local\3xgcafe-Monitor-Endfield_Singleton` vs `Local\3xgcafe-Monitor_Singleton` |
| IPC 状态通道 | ✅ `3xgcafe-Monitor-Endfield` vs `3xgcafe-Monitor` |
| 工具注册通道 | ✅ `3xgcafe-Console-Endfield-Registry` vs `3xgcafe-Console-Registry` |
| 开机自启注册表值名 | ✅ `3xgcafe-Monitor-Endfield` vs `3xgcafe-Monitor` |
| 数据目录 | ✅ `%APPDATA%\3xgcafe\<工具Id>\`，Id 带后缀故不冲突 |
| 管理面板 | 两个**独立程序**，各自只管理自己那套工具 |

> ⚠️ **历史遗留（已修）**：特供版早期有两处漏改 —— `MiniMonitor-Endfield` 的自启值名、
> `ScreenGuard-Endfield` 的自启值名沿用了通用版的 `3xgcafe-Monitor` / `3xgcafe-Guard`，
> 两版会**互相覆盖开机自启**；`WallpaperPure-Endfield` 与 `AgentHalo-Endfield` 的注册管道
> 也曾指向通用版面板，导致工具去错误的面板报到。现已全部改为带 `-Endfield` 后缀，
> 且特供版在每次读写自启项时会**主动删除通用版的同名值**，杜绝二次冲突。

## 目录结构

```
Endfield/                    特供版（当前日常使用）
  <工具>-Endfield/           源码（各工具相互独立，不共享代码）
  便携版/                     绿色版 exe，双击即用
  _design/                    外观设计稿截图

Legacy/                      通用版（开源主线）
  <工具>/                     源码
  exes/                       产物：exe + 可分发的 rar
```

> **易混淆点**：仓库根的 `legacy/` 是**更早的版本线**（3xgcafe Console 面板建立之前），
> 与本目录下的 `Legacy/`（通用版 v2.0.0）**不是同一套东西**。
