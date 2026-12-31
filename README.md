<p align="center"><img src="docs/banner.png?v=ant133" alt="Sill" width="100%"></p>

# Sill

一只趴在你窗口边上的小毛孩。

A small someone who leans on the edge of your window.

- 复制过的东西它替你揣着，点一下摊开，拖出去就用；按住 ⌘/ctrl 点几张，图和字一把送过去
- 便签：支持纯文本 todo 和定时提醒，比如复制一段工作通知，它自动认出里面的待办和截止时间，到点了来叫你（“明天”“下周三”这类说法按复制当天算）
- 填表时认得哪格该填什么，一次贴完
- 陪你的 agent 干活：Codex、Claude Code、Kiro、KiroCrew、opencode、pi、Copilot CLI，右键「搭档」挑一个。只读它们自己在本机写的记录，不装钩子、不联网
- 世界角落 FM
- 上班模式 ⌃⌥K/ctrl+alt+K 躲猫猫
- 支持中英日
  
macOS 13+，Apple 芯片和 Intel 都行。win 支持10、11，装上就能用。macOS头一回它会问你要一次「辅助功能」：替你按 ⌘V、替你填表要用，别的不用。不给也行，图照样拽，字他提醒你自己按 ⌘V。

剪贴板纯本地无联网。收音机联网。


## 下载 / Download

到 [Releases](https://github.com/idleprocesscc/sill/releases) 下载：

- **macOS**：`Sill.dmg`，打开后把 Sill 拖进右边的「Applications」。
  Open it and drag Sill onto Applications.
  - 也可以下 `Sill-mac.zip`，解压后自己把 Sill 拖进「应用程序」。 / Or grab `Sill-mac.zip` and drag it in yourself.
- **Windows 10/11 x64**：`Sill-win-x64.zip`，解压后双击 `Sill.exe`，不用安装。需要 WebView2（Windows 11 自带）。

### 第一次打开 / First launch

Sill 没有花钱买苹果和微软的签名，所以第一次打开系统会拦一下。照着点一遍就好，之后就不问了。

Sill isn't paid-signed by Apple or Microsoft, so the system stops it the first time. Click through once and it won't ask again.

**macOS**（15 起「右键 → 打开」不管用了，要去设置里放行 / since macOS 15, right-click → Open no longer works)

1. 双击 Sill，弹出「未打开 Sill」，点「完成」。
   Double-click Sill. When it says Sill wasn't opened, click **Done**.

   <img src="docs/install/mac-1.png" alt="未打开 Sill / Sill Not Opened" width="280">

2. 打开「系统设置 → 隐私与安全性」，滚到最底下，在「已阻止 Sill」旁边点「仍要打开」（繁体界面叫「強制打開」）。
   Open **System Settings → Privacy & Security**, scroll to the bottom, and click **Open Anyway** next to the Sill line.

   <img src="docs/install/mac-2.png" alt="隐私与安全性里的「仍要打开」 / Open Anyway in Privacy & Security" width="420">

3. 再弹一次确认框，点「仍要打开」（「強制打開」），输一下开机密码。
   One more box pops up. Click **Open Anyway** and enter your password.

   <img src="docs/install/mac-3.png" alt="再次确认 / Confirm Open Anyway" width="280">

macOS 13、14 还可以直接右键 Sill →「打开」。 / On macOS 13–14 you can still right-click Sill → **Open**.

**Windows**

1. 双击 `Sill.exe`，出来蓝色的「Windows 已保护你的电脑」，点「更多信息」。
   Double-click `Sill.exe`. On the blue "Windows protected your PC" box, click **More info**.
2. 点「仍要运行」。
   Click **Run anyway**.
3. 如果解压出来双击没反应：右键 zip →「属性」→ 勾上「解除锁定」→「确定」，再重新解压。
   If double-clicking does nothing: right-click the zip → **Properties** → tick **Unblock** → **OK**, then unzip again.

卸载：右键小人 → 最底下「卸载 Sill…」，会把它装过的 agent 钩子和数据一起清掉。

## 源码 / Source

- macOS：根目录 `app/`、`web/`，`./build.sh` 编出 `dist/Sill.app`（要 Xcode 命令行工具和 Node）。
- Windows：`windows/`，说明见 [windows/README.md](windows/README.md)。

---

各家 agent 的记录格式，有几处是照 [agent-hud-open](https://github.com/jazzenchen/agent-hud-open)（Apache-2.0）的文档和代码学的。谢谢。

「替我点头」接各家权限钩子的做法，是看 [AgentBar](https://github.com/michalstrnadel/AgentBar)（MIT）和 [parley](https://github.com/AzarudeenshariffA/parley)（MIT）学的：钩子不说话就等于没人决定、交还给那家自己问。Kiro、Codex 那头替你在终端里按键的做法（只认 tty 找标签、按之前确认终端在最前头且没按着修饰键、键与键隔 50 毫秒、Terminal.app 和 iTerm2 用 AppleScript 按 tty 选标签）照着 AgentBar 的 `KeystrokeApprover.swift`、`TerminalFocus.swift` 写的，AppleScript 那两段是照它改写的。谢谢。

---

nerolette 和 Claude 一起做的。

Made by nerolette and Claude.

源码公开，非商用：[PolyForm Noncommercial 1.0.0](LICENSE.md)。个人用、学习、改着玩、非营利组织用都可以，拿去商用请先联系。第三方代码的许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

Source-available for noncommercial use under [PolyForm Noncommercial 1.0.0](LICENSE.md). Third-party notices: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
