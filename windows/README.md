# Sill for Windows

By Nerolette.

A desktop pet that perches on window edges, keeps what you copy, makes sticky-note reminders, fills web forms and follows local coding agents.

## Requirements

- Windows 10 1809 or later (x64), with the WebView2 Runtime (built into Windows 11)
- .NET 8 SDK
- Node.js (only to bundle `web/` with esbuild)

## Build

```powershell
# bundle the front end into win\dist-web
powershell -ExecutionPolicy Bypass -File win\build-web.ps1

# debug build
dotnet build win\Sill.Win

# self-contained release: win\out\Sill\Sill.exe and win\out\Sill-<version>-win-x64.zip
powershell -ExecutionPolicy Bypass -File win\pack.ps1
```

Self-tests: `Sill.exe --exam`, `--nod-exam`, `--know-exam` write their results to `%TEMP%`.

## Layout

- `web/`: the pet, cards, notes, form card and work-mode tag, drawn in WebView2 (three.js)
- `win/Sill.Win/`: the Windows shell (C# .NET 8, WPF + WebView2)
  - `Pet*.cs`, `PetWindow.cs`, `Menus.cs`: the pet, its windows, menus and tray
  - `Slips.cs`, `PetSlips.cs`, `CardsWindow.cs`, `Give.cs`: clipboard cards and dropping them into apps
  - `Notes.cs`, `When*.cs`: sticky notes and reading dates and times out of text
  - `Know.cs`, `PetKnow.cs`: form filling
  - `Agents*.cs`, `Nod*.cs`, `HookCli.cs`: agent session logs and approval signs
  - `Work.cs`, `Radio.cs`: work mode and the radio
- `win/AGENT_HOOKS.md`: how agents can report to Sill through hooks
- `win/dsh-sill-mates/`: companion plugin for DeepSeek Harness

User data lives in `%APPDATA%\Sill`.
