# 把 Sill 搬到 Windows

给接手的 agent。先读完这页再动手，尤其是「先验这三件」。标了「没验过」的是推断，以你在真机上看到的为准。

## 他是谁

一只趴在你窗口边上的小人。主要的事只有一件：你复制的东西他替你揣着，要用的时候一把拽过去。其余（便签、搭档、填表、收音机、上班模式）都是顺手。
好坏的标准不是功能齐，是**像活的、不挡路、一眼看得懂**。拿不准就少做一样。

## 哪些直接搬，哪些重做

| 东西 | 在哪 | 怎么办 |
|---|---|---|
| 小人本身：脸、动作、画风、气泡、云、咕叽、收音机的样子 | `web/`（three.js，一个网页） | 原样用，一个字都不用改。放进 WebView2 |
| 词典、台单、嗓子 | `web/words.json` `stations.json` `voices.json` | 原样用 |
| 认地址、认时间的规则 | `app/Know.swift` `app/Notes.swift` 里的 `When` | 照着翻成 C#。正则基本能直接搬，改完拿下面那份考卷对 |
| 看 agent 的流水账 | `app/Agents.swift` | 逻辑照搬。家目录换成 `%USERPROFILE%`，各家在 Windows 上的位置要现查，别信我 |
| 壳：窗口、趴边、拖拽、粘贴、菜单 | `app/main.swift` `Work.swift` | 重写 |
| 牌、便签的画面 | Swift 画的 | **改用网页画**，别用 GDI。画一次，以后 Mac 也能换过来 |

网页和壳之间只有一条缝：壳调 `window.pet.xxx(...)`，网页用 `webkit.messageHandlers.pet.postMessage({...})` 喊回来。WebView2 里在页面加载前塞一段，把它接到 `chrome.webview.postMessage`，网页就不用改：

```js
window.webkit={messageHandlers:{pet:{postMessage:m=>chrome.webview.postMessage(m)}}}
```

壳要应的声：`ready alive move drag drop ducked slipRects deal hands skin guest fm vol tip on crack play`。每一句在 `main.swift` 里 `d["…"]` 那一段都看得到怎么应的。漏应一句，他就可能当场消失（真出过）。

### 这一版（0.1.27）新添的：他有自己的日子了

没人理他的时候，他会偷偷打掌机、喝热可可、伸懒腰、打喷嚏。戏全在网页里，壳只要按时喂三句、听一句：

- `pet.idle(秒)`：键盘鼠标多久没动了。Mac 上跟着那轮巡逻喂，睡着就不喂。Windows 用 `GetLastInputInfo`。不喂，掌机永远不会出来；喂错了，人在打字他也敢掏。
- `pet.soon(分钟, 忙不忙)`：最近一张便签还有几分钟到点、搭档名单里有没有人正在写。每 20 秒一次。快到点或有人在写，他不开新戏。
- `pet.sleep(true/false)`：手离开十分钟（`nap`，默认 600 秒）叫他睡，人回来叫醒。
- 网页喊 `play`：`{play:true, cap:秒}` 是他掏出掌机了，手离开满 `cap` 秒之前别叫他睡；`{play:false}` 是收了，回到 `nap`。

谁压过谁写在 `pet.js` 的 `RANK` 一张表里：抱、拎 > 举牌 > 干活 > 收音机 > 睡觉 > 可可、掌机 > 小动作。壳不用管，照常喊 `busy` `knock` `sleep`，让位是网页的事。

验法：手离开鼠标两分半钟，他掏掌机；动一下鼠标，他唰地藏到背后看天；趁他看天点他一下，两手空空。鼠标是 `pet.look` 喂的，没喂对他就看不见你。

## 用什么写

首选 C#（.NET 8，WPF）加 WebView2。UI 自动化、剪贴板、拖拽都是现成的。包小，大多数 Win10/11 自带运行时。
不行再退到 Tauri，最后才是 Electron。

## 先验这三件，不成就别往下写

1. **透明**：一扇没边框、置顶、不进任务栏、不抢焦点的窗，里头 WebView2 背景全透，看得见后头的桌面。普通的 WebView2 控件叠不了透明，试 `WebView2CompositionControl`，`DefaultBackgroundColor` 设透明。（没验过）
2. **点得穿**：点在小人身上归他，点在空白处要穿到后头的窗口。Mac 上是每次鼠标动就问网页 `pet.hit(x,y)`，按结果切换；Windows 上对应切 `WS_EX_TRANSPARENT`，或者 `WM_NCHITTEST` 回 `HTTRANSPARENT`。
3. **不抢焦点**：点他、点牌的时候，你正打字的窗口光标不能丢。`WS_EX_NOACTIVATE`，`MA_NOACTIVATE`。

三件各录十秒给作者看。

## 对照表

| Mac 上 | Windows 上 |
|---|---|
| 盯剪贴板 `changeCount` | `AddClipboardFormatListener`，不用轮询 |
| 列窗口、取边框 `CGWindowList` | `EnumWindows` 加 `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`。别用 `GetWindowRect`，它带一圈看不见的边，趴上去会悬空 |
| 被盖住、最小化、别的桌面 | `DWMWA_CLOAKED`、`IsIconic` |
| 窗口动了跟着走 | `SetWinEventHook`（`EVENT_OBJECT_LOCATIONCHANGE`、`EVENT_SYSTEM_FOREGROUND`、`EVENT_SYSTEM_MOVESIZESTART/END`） |
| 辅助功能（找字框、填表） | UI Automation，**不用问用户要权限**，见面那句「先放我进来」在这边要拿掉 |
| 替按 ⌘V | `SendInput` Ctrl+V。所有话里的 ⌘ 都换成 Ctrl |
| 状态栏耳朵 | 托盘图标：唤回、工作模式、重新启动、退出 |
| 钥匙串加密存纸条 | DPAPI `ProtectedData`，CurrentUser |
| 不记密码 | 剪贴板带 `ExcludeClipboardContentFromMonitorProcessing` 或 `CanIncludeInClipboardHistory=0` 的一律不收 |

坑：
- 屏幕缩放。声明 PerMonitorV2，两块屏不同缩放时坐标要各算各的。
- 对方是管理员权限开的窗口时，`SendInput` 和 UI Automation 都够不着，安静放弃，字留在剪贴板里，说一声。
- 全屏游戏、演示时自己收起来：`SHQueryUserNotificationState`。
- 最大化的窗口上沿贴着屏幕顶，没地方趴，去左右边或者任务栏上头。

## 拽一把，怎么递

别用拖放去送东西。每个 app 收什么不收什么都不一样，Mac 上在这儿栽过。规矩是：

1. 拖的只是个样子。松手后把那扇窗叫到前头。
2. 找离松手最近的能打字的框（UIA 的 Edit 或 Document，跳过地址栏和密码框），松在框里就在那一点点一下。
3. 一样一样放进剪贴板、按 Ctrl+V。图后停 550 毫秒，字后停 300。
4. 找不着框就把字留在剪贴板，他说一句「按 Ctrl+V」。

单张图拖到资源管理器、桌面，照旧走真拖放（`CF_HDROP`）。

## 一步一步来

每步做完给作者看，点头了再走下一步。

1. 他趴在记事本窗沿上，窗口拖动他跟着，关了窗口他掉下来。点他会咕叽，右键有菜单（换形象、滤镜、大小 180/215/250 默认 215、语言、静音、退出）。
2. 复制，云鼓起来。点云，牌摊开，点一张进剪贴板。
3. 拽一把。在记事本、Chrome 里一个聊天框、Notion 里各成一次。
4. 便签和提醒，时间考卷全对。
5. 搭档、上班模式（Ctrl+Alt+K）、收音机、填表。

时间考卷（当作现在是 2026-12-27 周日 17:30）：
「五点去看房」明天 17:00；「20分钟后喝水」17:50；「每三天健身一次」明天 9:00 起隔三天；「每月31号九点对账」12-31 9:00，二月落在 28 号；「tonight at 11 stars」今天 23:00；「来週の月曜 10時半 会議」明天 10:30；「look at 5 houses」「我爱你」什么都不是。

## 别碰

- 只在本机，不联网（收音机除外），不加统计。
- 不加新功能，不改他的脸和话。觉得该改就写下来问。
- 日志里不许有剪贴板的内容。
- 没有代码签名证书时 SmartScreen 会拦，先别花钱，下载页写清楚怎么点。
