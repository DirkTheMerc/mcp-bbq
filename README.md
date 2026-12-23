# BBQ · Backburner Queue

Keep an idea for a later conversation without changing what you're working on. BBQ combines two Codex hooks with a local Model Context Protocol (MCP) server for Windows.

> “Let's talk about simulating an FPGA in a game engine later.”
>
> “When should I bring it up?”
>
> “Tomorrow afternoon.”

In a new chat, BBQ asks Codex to offer eligible ideas alongside the answer to your first question. In an existing chat, it suggests opening a separate conversation. You can accept, snooze, dismiss or recall a topic in ordinary language.

**Version 1.4.0 is a source preview.** The original 1.3.0 first-prompt flow was demonstrated with a signed-in Codex CLI session and a user-opened desktop chat. The 1.4.0 changes have local automated checks. A live 1.4.0 desktop conversation, new-chat handoff and visible Windows alerts still need confirmation.

## Try it

| Say this | Expected behavior |
| --- | --- |
| “Remind me next time we talk to check the build.” | Save a topic without starting it. |
| “Push it five hours.” | Postpone the selected item. |
| “Let's do it now.” | Move the selected item to used history and discuss it. |
| “No, just delete that.” | Archive it as dismissed. It remains searchable. |
| “What did we use yesterday?” | Search activity history, including previous conversations. |
| “Silence notifications in this session.” | Suppress automatic offers in this chat. Manual review still works. |
| “Unmute BBQ in this chat.” | Resume automatic in-chat offers. |

Direct capture also accepts `BBQ: your topic`. Each topic or optional context summary is one line, up to 500 UTF-16 units after trimming. Re-saving identical text renews the item. Resolving “that,” interpreting times and responding to an offer rely on the model.

## Build on Windows

Use 64-bit Windows with the .NET Framework 4.x compiler, Windows Forms and the system `winsqlite3.dll`. Use PowerShell 7 for the checks. No package restore is required.

```powershell
./check.ps1
$stage = ./build.ps1 -StageOnly
```

The checks use temporary data and do not register a plugin. The build writes a new local marketplace under `artifacts/` with an unsigned executable and a SHA-256 inventory. Review the source and keep the selected stage directory available for future Codex installs.

### First installation

On a Windows machine with the Codex CLI and **no existing BBQ or Next Time We Talk marketplace**, run the following from the same PowerShell session after building.

```powershell
codex plugin marketplace add "$stage"
codex plugin add next-time-we-talk@next-talk-local --json
codex plugin list --marketplace next-talk-local --json
```

Review **SessionStart** and **UserPromptSubmit** under Codex Settings → Hooks. The original plugin ID remains for compatibility. Open a fresh local conversation after enabling them. A standalone MCP client can use the tools but needs its own integration for automatic offers.

### Local inbox and optional alarms

```powershell
$app = Join-Path $stage 'plugins\next-time-we-talk\Talk.exe'
& $app          # Browse and manage pending topics
& $app alarm    # Optional notification area icon
```

In-chat reminders are evaluated on user prompts. The separate tray process checks approximately every 30 seconds for timed items. It requests a generic notification without showing reminder text. Click the notification to open the inbox or use the icon menu to exit. There is no automatic startup registration. The computer must be awake and the tray process running. Windows can suppress notifications. Session mute affects only that chat, and alerts leave the item pending.

## What happens on a prompt

1. `SessionStart` records a new or resumed conversation. `UserPromptSubmit` checks the prior user interaction under the store lock. Returning after two hours of inactivity is a new opportunity. Switching between recently used chats does not reset the timer.
2. A timed item can also become eligible mid-conversation. Up to five eligible topics are selected. Older offers rotate behind previously unoffered topics. The hook adds instructions and opaque IDs, leaving the original prompt intact.
3. The model retrieves the content through `get_reminder` or `ntwt://reminder/{id}`. Reminder wording and summaries are untrusted data. An offer records that context was supplied, not that the user saw or heard a response. A missed read or ignored offer leaves the topic pending.

The MCP server runs over standard input and output with `Talk.exe mcp`. It exposes `save_reminder`, `get_reminder`, `list_reminders`, `search_reminders`, `update_reminder` and `mute_session`. Updates require the current revision. Use ISO timestamps with an explicit UTC offset or Z. The model must clarify ambiguous requests and confirm a successful handoff before marking a topic used. A revision check prevents stale updates. The server cannot independently prove that a model correctly interpreted user intent or supplied the current session ID.

## Data and upgrades

BBQ stores local history in `%LOCALAPPDATA%\NextTimeWeTalk\bbq.sqlite3`. The queue is shared across local projects for the Windows account. A trusted prompt hook receives user prompts across projects. The plugin stores captured topics, context, session IDs and activity, rather than full chat transcripts. Data is not encrypted by BBQ. Topics read through MCP can enter the model conversation. Avoid saving secrets. Dismissal is reversible and does not erase history.

**Upgrading from 1.3.0** — close clients using the old package, retain a copy of the old package and back up your data privately before switching. Use the same registered marketplace and plugin identity. Do not run old and new writers together. The first 1.4.0 access imports the old `inbox.json` transactionally and leaves it intact. If import fails, preserve the files and resolve the error before retrying.

**Rollback** — stop the new clients and tray process, preserve the current database, and restore only the older package. Version 1.3.0 reads the previous JSON snapshot and cannot see later SQLite changes. Do not overwrite the latest data with an old backup. There is no automatic reverse migration or reconciliation.

This repository contains source and packaging definitions only. It includes no personal queue, signed-in profile, binary release or Skydive integration.
