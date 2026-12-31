# Feeding Sill from agent hooks

Sill can follow agents through their own **command hooks**. The hook process is just
`Sill.exe --hook`. It reads one event, writes a tiny status file for the running pet, prints
nothing, and exits `0` so it never blocks the agent.

Open this file from the pet's right-click menu: `陪谁干活` → `Agent hook 接入说明`.

## DeepSeek Harness (automatic, no hook config)

DeepSeek Harness is wired in by the companion Host plugin in
`dsh-sill-mates/`. The plugin writes `%APPDATA%\Sill\deepseek-agents.json` every 1.5
seconds with every live root session's id, title, working directory, state, coarse
tool kind, and start time. Sill merges it into `陪谁干活` under `DeepSeek`; no
command hook or manual selection is required to discover the session. Selecting a
`DeepSeek` row makes the pet follow that session's running, waiting, error, and
finished states. Subagent and side sessions are omitted. Only state metadata is
written to the snapshot; prompts, assistant text, tool arguments, and tool output are not.
When Sill's `喊我审批` is on, the same plugin also sends an approval request's tool name,
audit reason and the requester-supplied localized display text over `127.0.0.1` to the
local Sill process; the plugin does not store that request itself.

The companion plugin lives in the `dsh-sill-mates` directory of the source and
is installed through DSH's Plugins system. Disabling it removes the snapshot; Sill
drops the DeepSeek rows on its next poll. A stale or removed snapshot (DSH closed
or crashed) is ignored after 15 seconds.

For permissions, the plugin prepends a listener to DSH's `approval/request` waterfall.
It returns `allowed-once` for a pet allow and `rejected` for a pet deny. If Sill is
not running, the toggle is off, the pet is hidden, signs are passed, or the wait
times out, it calls `next()` so DSH shows its normal approval prompt. While the pet
signs are shown, the normal DSH prompt is held back; passing brings it back.

The running pet polls `%APPDATA%\Sill\agent-hooks` (or the folder selected by `SILL_DATA`) and
merges those sessions into `陪谁干活`. The hook store contains only app, session id, title,
working directory, event kind, and time. Prompts and tool arguments are not stored.

## Command forms

```text
Sill.exe --hook                        read builtby-win/agent-hooks AgentEvent JSON from stdin
Sill.exe --hook claude-code            read raw Claude Code hook JSON from stdin
Sill.exe --hook gemini-cli             read raw Gemini CLI hook JSON from stdin
Sill.exe --hook cursor                 read raw Cursor hook JSON from stdin
Sill.exe --hook copilot                read raw GitHub Copilot hook JSON from stdin
Sill.exe --hook codex                  read raw JSON from stdin or the last `{...}` argument
Sill.exe --hook --json "{...}"         same, with JSON on the command line
Sill.exe --hook --app "My Agent" --id s1 --event start --kind write
Sill.exe --hook --app "My Agent" --id s1 --event stop
```

`--event` takes `start`, `tool`, `wait`, `stop`, `error`, `end`, `idle`, or `cancel`.
`--kind` is `read`, `write`, `find`, `agent`, or `run`. `--tool Read` derives the kind from a
tool name. `--name` sets the menu label and `--cwd` the working directory.

The app alias after `--hook` is not needed for the normalized AgentEvent: its `harness` field
decides whether it shows up as Claude Code, Codex, Gemini CLI, Copilot, Cursor, pi, opencode,
Kiro, and so on. For raw native hooks, pass the alias explicitly.

## Permission signs (`--nod <app>`)

`陪谁干活` → `喊我审批` sets this up after showing a diff and keeps a
`<file>.sill-bak-<yyyyMMdd-HHmmss>` copy of every existing file it changes. The manual
entries are listed here for reference; turning the toggle off removes only Sill's own
entries (identified by `--nod`). The hook is inert while the toggle is off because
`%APPDATA%\Sill\nod.json` only exists while Sill's broker is running.

Claude Code, under `hooks.PermissionRequest` in `%USERPROFILE%\.claude\settings.json`:

```json
{
  "matcher": "",
  "hooks": [
    {
      "type": "command",
      "command": "C:\\path\\to\\Sill.exe",
      "args": ["--nod", "claude"],
      "timeout": 120
    }
  ]
}
```

Codex, under `hooks.PermissionRequest` in `%USERPROFILE%\.codex\hooks.json` (shell form):

```json
{
  "matcher": "",
  "hooks": [
    {
      "type": "command",
      "command": "\"C:\\path\\to\\Sill.exe\" --nod codex",
      "timeout": 120
    }
  ]
}
```

WorkBuddy, under `hooks.PermissionRequest` in `%USERPROFILE%\.workbuddy\settings.json`.
WorkBuddy runs hooks through Git Bash on Windows, so its command uses POSIX single quoting:

```json
{
  "hooks": [
    {
      "type": "command",
      "command": "'C:\\path\\to\\Sill.exe' --nod workbuddy",
      "timeout": 120
    }
  ]
}
```

WorkBuddy caches hooks at startup: after enabling, fully exit WorkBuddy and open it again.
Requests only appear in its default (ask) permission mode; auto/bypass modes do not prompt.
WorkBuddy sessions also appear under `陪谁干活` without another hook: Sill reads their local
`%USERPROFILE%\.workbuddy\projects\*\*.jsonl` logs (message, reasoning, tool-call and
terminal-state records) for the session title, working directory, working/idle state and tool kind.
That passive watcher needs no network and writes nothing into WorkBuddy.

Kiro writes its own file, `%USERPROFILE%\.kiro\hooks\sill-nod.json`:

```json
{
  "version": "v1",
  "hooks": [
    {
      "name": "Sill nod",
      "description": "Ask on the desktop pet before Kiro's own prompt (added by Sill; turn it off from Sill's menu)",
      "trigger": "PermissionRequest",
      "action": { "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --nod kiro" },
      "timeout": 120
    }
  ]
}
```

`Sill.exe --nod <app>` reads one permission hook JSON from stdin, posts it to
`http://127.0.0.1:<random port>/nod?from=<app>` with the key from
`%APPDATA%\Sill\nod.json`, waits for the pet's answer, prints the harness's native
decision JSON on stdout, and always exits `0`. If Sill is not running, the toggle is
off, the user passes, the harness's client disconnects, a Claude transcript grows, or
90 seconds pass, it prints nothing so the harness shows its usual prompt. Only a
button press produces `allow` or `deny`; no request defaults to allow. The HTTP
listener is loopback-only and rejects a missing or wrong key. `AskUserQuestion` and
`ExitPlanMode` are skipped.

Claude Code, Codex and WorkBuddy are answered in their `hookSpecificOutput` /
`PermissionRequest` shape. Kiro gets the same object without `hookEventName`.
DeepSeek Harness needs no file changes: its plugin listens to `approval/request` and
uses a simple `{ "decision": "allow" | "deny" }` reply from the same broker.

Permission signs are installed only for Claude Code, Codex, WorkBuddy, Kiro and DeepSeek
Harness. Gemini CLI, Cursor and GitHub Copilot expose pre-tool hooks that run before
their permission policy and can intercept tool calls that would have been
auto-approved; automatically installing those would over-prompt, so their status
hooks remain available without permission signs.

## Option 1: builtby-win/agent-hooks (one shim, many harnesses)

[agent-hooks](https://github.com/builtby-win/agent-hooks) installs itself into the harnesses it
supports and turns their native hooks into one `AgentEvent` JSON shape. If you already use it,
drop this plugin next to its other plugins:

`%USERPROFILE%\.agent-hooks\plugins\sill\plugin.json`

```json
{
  "name": "sill",
  "version": "1.0.0",
  "hooks": {
    "UserPromptSubmit": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }],
    "PreToolUse": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }],
    "PostToolUse": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }],
    "PermissionRequest": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }],
    "Stop": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }],
    "SessionEnd": [{ "command": "\"C:\\path\\to\\Sill.exe\" --hook" }]
  }
}
```

Replace the path with the installed `Sill.exe`. Sill only observes; it never emits a verdict,
so every hook exits allow with no stdout. Use agent-hooks' own installer to register its shim
with whichever harnesses you use.

## Option 2: Claude Code native hooks

Add these entries to `%USERPROFILE%\.claude\settings.json` under `hooks`. Keep any existing
entries you already have.

```json
{
  "hooks": {
    "UserPromptSubmit": [
      { "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ],
    "PreToolUse": [
      { "matcher": "*", "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ],
    "PostToolUse": [
      { "matcher": "*", "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ],
    "Notification": [
      { "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ],
    "Stop": [
      { "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ],
    "SessionEnd": [
      { "hooks": [{ "type": "command", "command": "\"C:\\path\\to\\Sill.exe\" --hook claude-code" }] }
    ]
  }
}
```

Claude Code sends the hook JSON on stdin. Sill reads `UserPromptSubmit` as working,
`PreToolUse` / `PostToolUse` as tool activity, permission notifications as waiting,
`Stop` as finished, and `SessionEnd` as closed.

## Option 3: Codex notify

Codex's `notify` setting runs on turn completion and passes a JSON argument. Add or replace it
in `%USERPROFILE%\.codex\config.toml`:

```toml
notify = ["C:\\path\\to\\Sill.exe", "--hook", "codex"]
```

Codex appends its notification JSON as an argument; Sill accepts it there or add `--json` before
hand-written JSON. This is completion-only; the built-in Codex session watcher supplies the
working / tool / error states.

## Other harnesses

Any command hook that writes raw JSON to stdin can call `Sill.exe --hook <alias>`. Aliases
include `gemini-cli`, `copilot`, `cursor`, `windsurf`, `amp`, `droid`, `kiro`, `pi`, and
`opencode`. Event names are matched flexibly (`PreToolUse` / `pre_tool_use` / `BeforeTool`,
`Stop` / `agentStop` / `agent-turn-complete`, and so on), so a new harness usually works
without changing Sill. The open-source [Agentic Tools Almanac](https://github.com/Ar9av/agent-manual)
has a cross-reference of native hook names and config files; if a harness reports past the
known aliases, pass its own name with `--app` and the same command still works.

After a hook post, right-click the pet: the session appears under `陪谁干活`, with `●` while it
is working and `✋` while it is waiting for you. Choose it exactly like the built-in Codex /
Claude Code sessions and the pet follows its working / done states.
