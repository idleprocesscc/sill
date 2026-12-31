# Sill mates

This small DeepSeek Harness Host plugin reports live session states to the Windows
Sill desktop pet.

While loaded it keeps `%APPDATA%\Sill\deepseek-agents.json` up to date every 1.5
seconds. Sill reads that snapshot and lists each root DeepSeek Harness session in
its `陪谁干活` menu. Opening a session in DSH, pausing for approval or a
question, an error, and returning to idle are reflected in the pet. Subagent and
side conversations are omitted.

The snapshot contains only:

- session id and title,
- working directory,
- state (`running`, `waiting`, `idle`, or `error`),
- a coarse tool kind (`run`, `read`, `write`, `find`, or `agent`),
- start and update timestamps.

Prompts, assistant messages, tool arguments, and tool output are never written
to the snapshot. Removing or disabling the plugin removes the snapshot, and
Sill removes the DeepSeek entries on its next poll.

## Permission signs

When Sill's `喊我审批` toggle is on, Sill runs a loopback-only permission server
and writes its random port and key to `%APPDATA%\Sill\nod.json`. This plugin
prepends a listener to DSH's `approval/request` waterfall. It sends the tool
name, the audit reason, and the requester-provided localized display text to
that server and waits for Sill's pet to show ○ / ✕.

An allow becomes `allowed-once`; a deny becomes `rejected`. If Sill is not
running, is not showing signs, the user passes or closes the request, waiting
times out, or anything fails, the listener calls `next()` so DSH shows its
normal approval prompt. While the pet is showing the signs, DSH's own prompt is
held back; passing or timing out brings it back. The connection is only to
`127.0.0.1`, and the plugin never stores the request.

On non-Windows hosts the file goes to the platform Sill data folder; the main
target is the Windows Sill build, where its data folder is
`%APPDATA%\Sill`.
