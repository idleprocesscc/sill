<p align="center"><img src="docs/banner.png?v=7d1ad46" alt="Sill" width="100%"></p>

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

- **macOS**：`Sill-mac.zip`，解压后把 Sill 拖进「应用程序」。没有正式签名，第一次打开要右键 →「打开」。
- **Windows 10/11 x64**：`Sill-win-x64.zip`，解压后双击 `Sill.exe`，不用安装。需要 WebView2（Windows 11 自带）。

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
