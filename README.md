# BBQ · Backburner Queue

Keep an idea for a later conversation without changing what you're working on. BBQ combines two Codex hooks with a local Model Context Protocol (MCP) server for Windows.

[How a bottled water idea changed BBQ](docs/JOURNEY.md) · [Changelog](CHANGELOG.md) · [Design decisions](docs/DECISIONS.md) · [Field tests](docs/FIELD-TESTS.md)

> [!IMPORTANT]
> <strong><ins>After installing or updating BBQ, review both hooks before starting a new chat.</ins></strong>
>
> Open **Codex Settings → Hooks → BBQ (Backburner Queue)**. Review and trust **SessionStart** and **UserPromptSubmit** if prompted. In the interactive Codex CLI, use `/hooks`.
>
> **Automatic reminders require both hooks.** The plugin can appear enabled and the MCP server can answer requests while automatic reminders are blocked. [See the approval and verification steps](#approve-both-hooks).

> “Let's talk about simulating an FPGA in a game engine later.”
>
> “When should I bring it up?”
>
> “Tomorrow afternoon.”

**Your new idea comes first.** When an automatic reminder interrupts a substantive new request, BBQ asks Codex to save a short project entry before showing the menu. The new entry stays separate from the offered list. For example, a request to plan a bottled water company could produce this opening.

> I saved your bottled water idea in BBQ, including distribution and supply chain. You also have nine topics across four projects.
>
> - BBQ · Five-hour reminders
> - BBQ · Personal queue size
> - BBQ · Save confirmations
>
> Say “show more” for the next seven.
>
> 1. **Continue the bottled water idea** and snooze the nine topics for two hours.
> 2. **Explore BBQ** and pick a saved topic.
> 3. **Open the BBQ dashboard** for details.

Choice 1 moves only the newly parked idea to used history and resumes the original prompt. Choices 2 and 3 leave the idea pending. A returning conversation offers a separate chat for a saved topic. Asking what a reminder means leaves it pending until you decide it's done. Reply according to the menu you actually see. In older versions option 2 meant snooze.

**One heads-up for the whole list.** BBQ gives Codex the total and the top three topics. Say “show more” to see the next seven, then ten at a time. Timed topics come first by deadline. For untimed topics the current project comes first, then other projects, oldest first in each group. You can choose a specific topic or snooze the entire list, including pages you haven't opened. Topics added after the offer stay separate.

**Version 1.7.0 is a Windows source preview.** A [live Windows CLI test](docs/FIELD-TESTS.md#lantern-loop) verified the three-choice opening and read back the saved project after one tool received permission. Ordinary desktop capture still needs a separate check. Codex decides whether to follow the instructions and call tools. Confirm the save receipt before relying on an entry.

## Analyze Chats

Ask **“Analyze my Codex chats for unfinished work”** for a read-only review. The host assistant uses its authorized history tools to look for deferred plans and open decisions. It should show a numbered shortlist with a source and reason for each suggestion, explain the scope it checked, and wait for you to choose which items to save. If you only mention feeling overwhelmed, the assistant should ask before reviewing history.

BBQ provides short instructions at MCP initialization and a read-only `get_chat_analysis_guide` tool. Neither can access chats. A host without a history connector can review excerpts you choose to share. History review consumes model context, so start with a project or a few recent chats. The assistant can misread intent, miss later decisions or overlook duplicates. Review suggestions before saving. The local dashboard remains available without chat analysis.

### Arrange the dashboard

Choose **All projects** to switch between **Master queue** and **By project**. The master queue is a single list. In the grouped view, use **+** or **−** to expand or collapse a project. Drag a heading by its grip to reorder entire groups and the project sidebar, leaving the master order alone. Each expanded group shows its topics in master order. Drag a topic within the group to change its relative position in the master queue while leaving every other project's slots untouched.

Drop a topic on a highlighted project in the sidebar to change its category. This also works for the only item in Uncategorized. **All projects** is a view and cannot receive drops. The **Move** button is available for choosing or creating a destination.

Drag a pending topic or an alert by its row. The orange line marks the insertion point. Hold near the top or bottom edge to scroll. Drop outside or press Esc to cancel. With the row selected, use **Ctrl+Home** for the top, **Ctrl+End** for the bottom, or **Ctrl+Up / Ctrl+Down** for one position.

Queue and Alerts keep independent local orders across restarts. A filtered drag rearranges the visible slots and leaves hidden rows in place. After the first manual sort, new entries appear below the ordered rows. History keeps its existing sort. Dashboard order leaves notification timing, chat offers and review decisions unchanged.

### Review suggestions in Alerts

For a read-only conversation preview, ask to analyze chats. To stage suggestions, ask **“Put the suggestions in dashboard alerts.”** The assistant proposes a short topic, reason, destination, source chat identifier and optional related project. These are saved locally, separate from active reminders. A mismatch between a project label and a folder should prompt a question before either identity is assumed. An earlier attempt can stay separate from a fresh start. A related project is a contextual note and never redirects a folder.

Open the bell in the dashboard. **Add to BBQ** creates one reminder. **Ignore** suppresses the same source, idea key and destination in future reviews. Reworded suggestions with different keys may still recur. Ignored proposals remain in the local database. No decision changes a file or starts a task. Recheck existing reminders if a duplicate is blocked.

The host can call `propose_review_alert` and `get_review_results`. The originating session gets an aggregate hint on its next eligible prompt. The model can read durable receipts by session and sequence. This is not a live push to a running model. Session IDs are routing information, not proof of identity. Decisions are made in the local UI. Existing MCP write tools remain separate and depend on user intent and host permissions.

## Open the dashboard

Say **“Show me the BBQ dashboard”** in a local Codex chat or CLI with the plugin enabled. The model can call `open_dashboard` with no arguments. Its response carries just a launch flag. It cannot tell whether the window appeared. To skip model calls entirely, run the executable with the `dashboard` argument on the same Windows desktop.

**Done at the bottom closes the dashboard** and leaves the queue alone, even with a topic selected. Select a topic to reveal the green **✓ Done** on that row. This moves just that topic to used history. In **View history**, select its row and choose **Restore** to bring it back. Esc clears selection. Ctrl+Enter activates the selected row action.

The dashboard has no snooze button. Only topics with explicit future deadlines show their time remaining, refreshed about every 30 seconds. Ordinary topics show Ready. The inactivity rule and in-chat postponement still work.

Browse projects, search topics and notes, add or move work and archive topics. **Copy reference** puts only the selected ID with a BBQ prefix on the clipboard. Paste it into chat to discuss one item. Its text and recent history can then enter the conversation. A dashboard request doesn't remove text already in chat.

**Project assignment** uses the current local Windows working folder when the hook supplies a usable `cwd`. BBQ stores the folder name and a hash of its normalized path. A folder is a hint. Different folders, renames and worktrees can produce separate projects. A path hash is not a secret. Existing records stay Uncategorized until moved. Model-assisted captures can specify a project or choose Uncategorized for unrelated topics. Direct capture uses the folder default. Identical text in separate projects stays separate.

The MCP tools `get_queue_summary`, `move_reminder` and the `project` filter on list and search support chat-only clients. Opening the window requires the Windows desktop running the MCP server. Remote clients cannot display that window on a different machine.

## Try it

| Say this | Expected behavior |
| --- | --- |
| “Remind me next time we talk to check the build.” | Save a topic without starting it. |
| “Push it five hours.” | Postpone the selected item. |
| “Let's do it now.” | Discuss the selected item. Mark it used only when you confirm it's done. |
| “No, just delete that.” | Archive it as dismissed. It remains searchable. |
| “What did we use yesterday?” | Search activity history, including previous conversations. |
| “Silence notifications in this session.” | Suppress automatic offers in this chat. Manual review still works. |
| “Unmute BBQ in this chat.” | Resume automatic in-chat offers. |
| “Stop reminders until tomorrow.” | Pause automatic offers in every local chat and optional tray alerts until 12:00 AM local time. |
| “What's on BBQ?” | Show the queue on demand, even during quiet time. The pause stays in effect. |
| “Resume reminders.” | End the cross-chat pause early. Individual chat mutes stay in effect. |

Direct capture also accepts `BBQ: your topic`. Keep each topic and its context to one line of up to 500 UTF-16 units each after trimming. Re-saving identical text renews a topic. For conversational saves the assistant resolves “this” and summarizes the background, decisions, constraints, next step and source if known. The notes appear on the selected dashboard row. Automatic previews omit them. `get_reminder` retrieves the notes and available source session, so the assistant can search further when useful.

The assistant should skip automatic project creation for greetings, sensitive material, follow-ups, examples, queue commands and requests to leave something unsaved. These are model instructions. The server checks the session, current offer, single-use window and exact duplicates. It cannot verify the model's judgment. A failed or skipped save can leave the request only in chat. Closing the chat after a successful save leaves the project pending.

### When the clock runs

In an existing session ordinary messages reset the two-hour inactivity timer. A direct save 49 minutes into the interval leaves 71 minutes. A conversational save can do the same when Codex passes the current hook's capture token with the save. Other conversations have separate clocks. An explicit deadline, including a list snooze, can make topics eligible during active work. BBQ checks on the next submitted prompt.

### Quiet time

“Stop reminders until tomorrow” uses the next calendar midnight in the computer's local time zone when the pause is set. It does not postpone or dismiss individual items. After the pause expires, a chat active across midnight can offer eligible items on its next prompt. The optional tray process can alert on its next check. An explicit request to list or search saved ideas works throughout. To push just one topic back, say “remind me about that tomorrow” instead.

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

### Approve both hooks

<strong><ins>Required for automatic reminders on first install and whenever the installed package changes.</ins></strong>

1. Open **Codex Settings → Hooks** or enter `/hooks` in the interactive Codex CLI. Find **BBQ (Backburner Queue)**. The plugin ID still uses `next-time-we-talk` for compatibility.
2. Review **SessionStart**. It receives conversation metadata and records whether the chat is new or resumed.
3. Review **UserPromptSubmit**. It receives prompts across local projects, captures explicit requests and checks which topics are due. Trust both hooks only after reviewing the package. Confirm both are enabled with no review pending.
4. With a pending topic that is due, open a **fresh local Codex chat**. Send an unrelated first prompt. Check that the current request comes first, then the reminder preview and three choices. Choose 1 to resume the original request. A chat opened before approval can miss the startup event.

Codex checks the plugin contents as well as the hook definitions. Replacing the executable, manifest or skill can require approval again even if `hooks.json` stayed identical. BBQ cannot approve its own hooks. See [Codex hook review and trust](https://learn.chatgpt.com/docs/hooks#review-and-trust-hooks).

#### Can hook approval be automatic?

| Approval method | Available in Codex? | Suitable for BBQ users? |
| --- | --- | --- |
| BBQ approves its own hooks | No | No. A local plugin cannot grant itself trust. |
| You approve both hooks in **Settings → Hooks** | Yes | **Recommended for the desktop app.** |
| You approve both hooks with `/hooks` | Yes | Recommended for the interactive CLI. |
| An administrator supplies managed hooks through policy | Yes | For organizations with managed deployments. This does not automatically approve a locally installed copy of BBQ. |
| A one-time CLI trust bypass | Yes | No. It skips review for one invocation and leaves desktop approvals unchanged. |

Editing this README or the build instructions outside the installed package does not change the installed fingerprint. If you rebuild and install a different executable, check both approvals again.

If no reminder appears, check both approvals and ask “What's on the BBQ?” to distinguish an empty or postponed queue from a missed offer. A successful manual lookup verifies MCP access only. A standalone MCP client needs its own integration for automatic offers.

### Optional unattended capture

Hook trust and MCP write approval are separate. If a noninteractive client reports that interactive approval is unavailable, it can still read the list while failing to save the new project. For the local marketplace above, users who want unattended capture can add this [individual tool policy](https://developers.openai.com/plugins/build/plugins#configure-installed-server-policy) to their Codex `config.toml` and start a fresh chat.

```toml
[plugins."next-time-we-talk@next-talk-local".mcp_servers.reminders.tools.park_request]
approval_mode = "approve"
```

This allows the assistant to save a project summary before you answer the menu. It may misjudge what to save. The setting grants no additional permission to other tools, including `continue_request`. Leave it out to keep the existing approval behavior. To undo a new override, remove only the table and setting above. If you edited an existing policy, restore its earlier value. [Why we scoped it this way](docs/DECISIONS.md#adr-007)

### Local inbox and optional alarms

```powershell
$app = Join-Path $stage 'plugins\next-time-we-talk\Talk.exe'
& $app dashboard  # Project dashboard, no model call
& $app            # Classic inbox
& $app alarm    # Optional notification area icon
```

In-chat reminders are evaluated on user prompts. The separate tray process checks approximately every 30 seconds for timed items. It requests a generic notification without showing reminder text. Click the notification to open the inbox or use the icon menu to exit. There is no automatic startup registration. The computer must be awake and the tray process running. Windows can suppress notifications. Session mute affects only that chat, and alerts leave the item pending.

## Why BBQ saves ideas without spawning agents

When you say “BBQ that,” the current assistant already knows what “that” means and which details matter. It can call the MCP server directly. Keeping the save in the conversation reduces the chance of losing context in a handoff.

Delegating a single save usually costs more tokens. A second agent needs instructions and enough background to understand the idea, then it has to report back. The original conversation still occupies the same space in the main context window. A short save and its receipt leave little room for savings.

Agents can help when the host needs to review many chats or files. They can read the source material separately and return short summaries, keeping that material out of the main conversation. BBQ leaves delegation to the host.

## What happens on a prompt

1. `SessionStart` records a new or resumed conversation. `UserPromptSubmit` checks the prior user interaction under the store lock. Returning after two hours of inactivity is a new opportunity. Switching between recently used chats does not reset the timer.
2. At a new visit or a timed deadline the hook takes one snapshot of eligible IDs and revisions. It excludes a topic just captured by the hook, archived topics and future dates. It passes instructions and one opaque list token to Codex, leaving the original prompt intact.
3. The model calls `get_offer` for one page of untrusted reminder data. Later pages use the returned `nextOffset` on request only. An offer records a prompt opportunity. A missed read or ignored offer leaves topics pending.
4. Before reading saved data, Codex can call `park_request` once on the opening turn to preserve a new project. Only the summary and source session go into the entry. No prompt text goes into hook instructions. A matching existing item in the same project remains unchanged. The hook closes that write window on the next prompt.
5. On choice 1, `continue_request` snoozes the original snapshot and moves the unchanged parked item, if any, to used history in one transaction. A changed member, edited project entry or replay cancels the transaction. `snooze_offer` postpones just the offered list. These deadlines apply across chats. For a direct hook save, `add_capture_context` can fill empty notes for the same session and revision without creating another topic.

The MCP server runs over standard input and output with `Talk.exe mcp`. It exposes `save_reminder`, `get_reminder`, `get_offer`, `snooze_offer`, `list_reminders`, `search_reminders`, `update_reminder`, `mute_session`, `get_reminder_pause` and `set_reminder_pause`. The pause actions are `until_tomorrow`, `until` with an ISO timestamp, and `resume`. Item updates require the current revision. Use ISO timestamps with an explicit UTC offset or Z. The model should clarify ambiguous choices and leave discussed topics pending until completion is confirmed. A revision check prevents stale updates. The server cannot independently prove that a model correctly interpreted user intent or supplied the current session ID.

## Data and upgrades

> [!IMPORTANT]
> <strong><ins>After an upgrade or rollback, check both hook approvals again.</ins></strong> Follow [Approve both hooks](#approve-both-hooks) for the package now installed, then open a new chat.

BBQ stores local history in `%LOCALAPPDATA%\NextTimeWeTalk\bbq.sqlite3`. The queue is shared across local projects for the Windows account. A trusted prompt hook receives user prompts across projects. The plugin stores captured topics, context, session IDs and activity. Automatic project summaries can enter this shared local queue before you answer the menu. Data is not encrypted by BBQ. Topics read through MCP can enter the model conversation. Avoid saving secrets. Dismissal is reversible and does not erase history.

**Upgrading to 1.5.0** — back up the latest database privately first. BBQ adds project tables and a nullable project ID to items on first use. Older versions ignore these groups and can renew the wrong identically worded topic across projects. Avoid mixed writers. A rollback leaves the new data in place.

**Upgrading from 1.4.1** — keep your current database. The first use adds tables for the most recent offer per conversation and short-lived capture tokens. A package rollback leaves those tables in place. Reopen clients together so the hooks and MCP server understand the same tool names.

**Upgrading from 1.4.0** — keep your SQLite database. Version 1.4.1 adds a pause setting in a separate table on first use. Stop any old tray process and use the new version for alerts. Older processes cannot honor quiet time.

**Upgrading from 1.3.0** — close clients using the old package, retain a copy of the old package and back up your data privately before switching. Use the same registered marketplace and plugin identity. Do not run old and new writers together. The first 1.4.x access imports the old `inbox.json` transactionally and leaves it intact. If import fails, preserve the files and resolve the error before retrying.

**Rollback** — stop the new clients and tray process, preserve the current database, and restore only the older package. Version 1.3.0 reads the previous JSON snapshot and cannot see later SQLite changes. Do not overwrite the latest data with an old backup. There is no automatic reverse migration or reconciliation.

This repository contains source and packaging definitions only. It includes no personal queue, signed-in profile, binary release or Skydive integration.

## Keeping the project history current

Before publishing a version, review these four questions. Keep private transcripts, local identifiers and personal queue contents out of the repository.

- **What changed for users?** Update the [changelog](CHANGELOG.md) with the manifest version, changed behavior and any migration steps.
- **What tradeoff did we make?** Add a [decision record](docs/DECISIONS.md) for a consequential choice or reversal. Link the earlier decision if it changed.
- **What did we actually observe?** Record important [field tests](docs/FIELD-TESTS.md), including failed attempts and remaining gaps. Update the verification statement above.
- **Did this change the purpose of BBQ?** Add a chapter to the [journey](docs/JOURNEY.md) when a real example explains a turning point.
