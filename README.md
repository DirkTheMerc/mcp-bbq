# BBQ · Backburner Queue

**Save an idea without interrupting what you're working on.** BBQ is a Windows plugin for Codex. It keeps a local list of unfinished ideas and can bring them back when you start another conversation.

**[Compare Free & Pro](FEATURES.md)** · [See the dashboard](#open-the-dashboard) · [Install BBQ](#build-on-windows)

## TL;DR — Get started

**Already installed?** Tell Codex `BBQ: Try player trading in my game`. Then say `Show me the BBQ dashboard` to verify the save. Start a **new chat** and send a message to see whether Codex brings it back.

**First install only** · [Upgrading?](#changing-versions)

On 64-bit Windows with the Codex CLI and [build prerequisites](#build-on-windows), choose **Code → Download ZIP** on GitHub. Extract it to a folder you'll keep. Open **PowerShell 7** beside `build.ps1` and run these lines in order. Stop on any error.

```powershell
$stage = ./build.ps1 -StageOnly
codex plugin marketplace add "$stage"
codex plugin add next-time-we-talk@next-talk-local --json
```

> [!IMPORTANT]
> <strong><ins>Check both hooks after every install or update.</ins></strong> Open **Codex Settings → Hooks → BBQ** or enter `/hooks` in the interactive CLI. [Review and trust](#approve-both-hooks) **SessionStart** and **UserPromptSubmit** for automatic reminders. The second sees prompts across projects. [BBQ stores notes unencrypted on this PC.](#data-and-upgrades)
>
> Open a fresh chat and try the two prompts above. Keep the extracted folder, including `artifacts/`.

## How it works in a conversation

Imagine you're fixing a bug in a game. Halfway through, you realize you could use the inventory system to let players trade equipment. You want to finish the fix before you explore that idea.

> **You** — Let's talk later about letting players trade equipment. Put that in BBQ and keep going with the inventory fix.

Codex can save the idea under your game project and continue with the bug. Tomorrow you start a new chat to plan a puzzle library. Before showing the trading reminder, BBQ asks Codex to save your new project too. Here's how that can look.

> **I saved the puzzle library idea in BBQ.** You also have one earlier topic waiting.
>
> - **My game** — Let players trade equipment.
>
> **What would you like to do?**
>
> 1. Continue planning the puzzle library and postpone the game idea for two hours.
> 2. Explore the trading idea here.
> 3. Open the BBQ dashboard for details.

If you take the detour, the puzzle library stays in your queue. If you stick with the puzzle library, Codex can resume your original request without asking you to repeat it. You can also browse your projects in a separate window, even if you're using Codex from a terminal.

**Windows source preview · 1.7.0**

[Build and install](#build-on-windows) · [Try it](#try-it) · [Dashboard](#open-the-dashboard) · [Data and upgrades](#data-and-upgrades) · [How a bottled water idea changed BBQ](docs/JOURNEY.md)

Check for a successful save before relying on it. Codex can skip a tool call or need permission to write. The [live command-line test](docs/FIELD-TESTS.md#lantern-loop) verified the new opening and save after one tool received approval. Automatic project capture in an ordinary typed desktop chat still needs a separate check.

## Open the dashboard

Ask **“Show me the BBQ dashboard”** in a local Codex chat or command-line session. Or [open it directly](#local-inbox-and-optional-alarms) without a model call.

![BBQ dashboard showing Northwind expanded into three topics, a selected harbor illustration with its notes and a separate Done button on its row](docs/dashboard.png)

*The Windows dashboard with sample projects. The selected topic is ready to discuss. The ferry route has two hours left on its timer.*

When you know an idea is somewhere in a long list, you can often recognize it faster than you can describe it. Pick a project on the left, search its titles and notes, then select a row to see the details. To bring just that idea into chat, choose **Copy reference** and paste the result as a message. Codex can retrieve the topic and its background.

Opening the dashboard through Codex returns a launch status. Browsing and rearranging the list happen on your computer, so the model doesn't have to process every topic you skim. The window opens on the Windows machine running BBQ. A launch response alone can't tell you whether the window appeared.

### Which Done button?

| What you want | What to do |
| --- | --- |
| Close the dashboard | Click **Done** at the bottom. Your queue stays the same, even with a row selected. |
| Finish a topic | Select the row. Click the green **✓ Done** on that row to move it to history. |
| Set an idea aside indefinitely | Select it and choose **Archive topic**. It stays searchable in history. |
| Bring an item back | Click **View history**, select the item and choose **Restore**. |

Esc clears the selection. Ctrl+Enter activates the selected row's action.

### Arrange the dashboard

Under **All projects**, choose **Master queue** for one list that mixes projects, or **By project** to expand and collapse groups with **+** and **−**.

- **Change projects.** Drag a topic onto a highlighted project in the sidebar. You can move even the last item out of Uncategorized. **All projects** is a view. Use **Move** to choose or create a destination.
- **Move a group.** Drag its heading by the grip. The group and sidebar order change together. Your master list keeps its order.
- **Prioritize a topic.** Drag its row to the orange line. In a group or filtered view, only the visible entries trade places in the master list. Other projects keep their slots.

Hold near an edge to scroll. Drop outside the list and sidebar or press Esc to cancel. With a row selected, Ctrl+Up and Ctrl+Down move it one position. Ctrl+Home and Ctrl+End take it to the top or bottom.

The queue and review alerts remember their orders separately. After a manual sort, new entries appear below the ordered rows. History keeps its own order. Sorting the dashboard doesn't reschedule reminders or change which topics Codex offers first.

## Try it

| Say this | What to expect |
| --- | --- |
| “Remind me next time we talk to check the build.” | Save a topic for a later conversation. |
| “What's on BBQ?” | Review pending topics, including ones you've postponed. |
| “What did I mean by the trading idea?” | Read its background. Asking about it leaves it pending. |
| “Push that one five hours.” | Postpone the selected topic. |
| “That's done.” | Move the selected topic to used history. |
| “No, just remove it.” | Archive the selected topic. You can still find it later. |
| “What did we use yesterday?” | Search activity across conversations. |
| “Silence notifications in this session.” | Mute reminders in this chat. Say “Unmute BBQ in this chat” to resume. |
| “Stop reminders until tomorrow.” | Pause automatic reminders across chats and optional tray alerts until local midnight. |
| “Resume reminders.” | End the global pause early. Individual chat mutes stay in effect. |

### What gets saved?

A topic is a short description of work to revisit. Its optional notes explain the background, decisions, constraints and open questions. For “let's talk about this later,” Codex can use the current conversation to work out what *this* means. The initial reminder preview leaves out the detailed notes. Ask about an entry to retrieve them.

For a direct save, type `BBQ: Check the build`. The topic and notes each have a one-line limit of 500 UTF-16 units after trimming. Some characters, including many emoji, use two units. Saving the same wording in the same project again renews an ordinary reminder. Automatic capture of an interrupted project rejects exact duplicates.

When Codex supplies a working folder, BBQ can use its name to group related work. Two folders with the same name can represent different projects. A rename or another working copy can create a separate group. Use **Move** to correct a filing mistake. The assistant can also name a project explicitly or choose **Uncategorized**.

### When does a reminder appear?

- **New conversation.** BBQ checks on the first submitted message. Opening an empty chat by itself doesn't produce a reply.
- **Returning conversation.** After two hours without ordinary activity, the next message can trigger a reminder. Switching tabs alone doesn't reset the clock. A save during active work can leave the timer running. For example, if you save an idea 49 minutes into a quiet interval, the next check can still be 71 minutes away.
- **Timed topic.** If you postpone a topic until 3 pm and next send a message at 4 pm, that's when Codex can bring it up. For alerts outside a conversation, see the optional [Windows tray program](#local-inbox-and-optional-alarms).

One heads-up covers all topics ready for discussion. Timed entries come first by deadline. Untimed entries from the current project come next, then other projects, oldest first within each set. Codex shows up to three short titles. Say **“show more”** for up to seven more, then ten at a time.

### What happens when you choose?

When older reminders interrupt a new project, BBQ asks Codex to *park* that project. Parking saves a summary in the same queue, separate from the group of older topics already counted for the menu.

1. **Continue your request.** Resume what you came to do. A successful choice moves the unchanged parked entry into history and postpones the entire older group for two hours, including unseen pages. This postponement applies across chats. Later additions keep their own schedule.
2. **Explore BBQ.** Pick a topic to discuss here. If you're returning to an existing chat, Codex can offer a new chat instead. The parked project stays pending.
3. **Open the dashboard.** Browse the queue before deciding. Opening it alone changes no topic's status.

Older two-choice menus used different numbers. Follow the wording of the menu in front of you. If a topic changed while you were deciding, BBQ may ask you to review the list again.

### Quiet time

“Stop reminders until tomorrow” ends at the next calendar midnight in the computer's local time zone. A pause leaves each topic's date and status alone. You can still ask for the list while it's quiet. To delay just one item, say “remind me about that tomorrow” instead.

## Analyze Chats

Imagine you started three projects last month and can't remember where you left each one. Ask **“Analyze my Codex chats for unfinished work.”** An assistant with permission to read those chats can suggest work to revisit. Ask for a particular project or time period to limit how much history it reads.

BBQ supplies a review guide. The assistant's host supplies access to the conversations. If that access isn't available, you can provide selected excerpts. The first review should give you a shortlist with a source and reason for each suggestion. It should also say what it covered. You decide which ideas belong in the queue.

### Review suggestions in Alerts

Say **“Put the suggestions in dashboard alerts.”** Open the bell in the dashboard when you're ready. A suggested task can be wrong, especially when someone renamed a project or started over in a new folder. Ask for clarification if the names disagree.

- **Add to BBQ** creates one pending topic in the proposed project.
- **Ignore** records your decision for that source chat, idea key and destination. A differently identified suggestion could appear again.

Neither choice edits project files or starts the work. The originating chat can check your decisions on a subsequent message. An idle assistant won't receive a live notification.

## Build on Windows

This repository ships source. You'll need a 64-bit Windows computer, the .NET Framework 4.x compiler, Windows Forms, the system `winsqlite3.dll`, PowerShell 7 and the Codex CLI. Open PowerShell 7 in the root of this repository. Run one command at a time. If a check, build or installation command fails, stop and resolve the error before continuing.

```powershell
./check.ps1
$stage = ./build.ps1 -StageOnly
```

The checks use temporary data and don't register a plugin. The second command creates a fresh local marketplace under `artifacts/` containing an unsigned executable and a SHA-256 inventory. Run `$stage` to see the exact folder and keep a record of it. Keep the folder available for Codex and this PowerShell session open for the next steps. [Already installed?](#changing-versions)

### First installation

On a Windows machine with the Codex CLI and **no existing BBQ or Next Time We Talk marketplace**, run the following from the same PowerShell session after building.

```powershell
codex plugin marketplace add "$stage"
codex plugin add next-time-we-talk@next-talk-local --json
codex plugin list --marketplace next-talk-local --json
```

Look for the installed entry with `pluginId` set to `next-time-we-talk@next-talk-local`, `version` set to `1.7.0` and both `installed` and `enabled` set to `true`. If you see something else, check the selected marketplace and package before continuing.

### Approve both hooks

<strong><ins>Required for automatic reminders on first install and whenever the installed package changes.</ins></strong>

Before approving, [review what BBQ stores](#data-and-upgrades). The prompt hook sees messages across local projects. When a save is permitted, a project summary can enter the shared, unencrypted local queue before you answer the menu.

1. Open **Codex Settings → Hooks** or enter `/hooks` in the interactive Codex CLI. Find **BBQ (Backburner Queue)**. The plugin ID still uses `next-time-we-talk` for compatibility.
2. Review **SessionStart**. It records whether the conversation is new or resumed.
3. Review **UserPromptSubmit**. It receives prompts across local projects, captures explicit requests and checks which topics are due. Trust both hooks only after reviewing the package. Confirm both are enabled with no review pending.
4. Save a harmless topic using a message such as `BBQ: Check the ferry timetable`. Open the dashboard and confirm the entry appears. Make sure it is ready and notifications are active.
5. Open a **fresh local Codex chat**. A chat opened before approval can miss the startup event. Send an unrelated project request you're comfortable saving. Look for your new idea first, the older topics and three choices. Choice 1 snoozes the whole offered list.
6. If Codex reports saving your new project, look it up in the dashboard before choosing. Check that the details match. If it reports a permission error, see [Optional unattended capture](#optional-unattended-capture).

An update can require review again even if `hooks.json` stayed identical. BBQ cannot approve its own hooks. See [Codex hook review and trust](https://learn.chatgpt.com/docs/hooks#review-and-trust-hooks).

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

This allows the assistant to save a project summary before you answer the menu. It may misjudge what to save. The setting persists across conversations. It grants no additional permission to other tools, including `continue_request`. Leave it out to keep the existing approval behavior. To undo a new override, remove only the table and setting above. If you edited an existing policy, restore its earlier value. [Why we scoped it this way](docs/DECISIONS.md#adr-007)

### Local inbox and optional alarms

In the session where you built BBQ, use the first line to locate the program. Then run the command for the window or alarm you want.

```powershell
$app = Join-Path $stage 'plugins\next-time-we-talk\Talk.exe'
& $app dashboard  # Project dashboard, no model call
& $app            # Classic inbox
& $app alarm      # Optional notification area icon
```

**Opening it again later.** In a new PowerShell session, `$stage` won't be set. Run `codex plugin list --marketplace next-talk-local --json` and find `source.path` for the installed local BBQ plugin. Open PowerShell in that folder, confirm its `plugin.json` version matches the installed package, and run `.\Talk.exe dashboard`. Use the registered package, since `artifacts/` can contain several test builds.

In-chat reminders are evaluated on user prompts. The separate tray process checks approximately every 30 seconds for timed items. It requests a generic notification without showing reminder text. Click the notification to open the inbox or use the icon menu to exit. There is no automatic startup registration. The computer must be awake and the tray process running. Windows can suppress notifications. Session mute affects only that chat, and alerts leave the item pending.

## Data and upgrades

> [!IMPORTANT]
> <strong><ins>After an upgrade or rollback, check both hook approvals again.</ins></strong> Follow [Approve both hooks](#approve-both-hooks) for the installed package, then open a new chat.

### What's on this computer?

BBQ stores topics, notes, session identifiers, activity and review decisions in `%LOCALAPPDATA%\NextTimeWeTalk\bbq.sqlite3`. The Windows account shares this queue across local projects. BBQ doesn't encrypt it. Dismissed items remain in history. Keep backups private and avoid saving secrets.

The trusted prompt hook receives submitted messages across projects. For automatic parking, the assistant should skip greetings, sensitive material, follow-ups, examples, queue commands and requests to leave something unsaved. These are instructions to the model. A summary can enter the local queue before you answer the menu. Topics fetched in chat can enter the model's context.

### Changing versions

For an existing local installation, building a new stage doesn't switch the registered marketplace. The procedure used for the 1.6.0 to 1.7.0 update kept the original source path.

1. Use `codex plugin list --marketplace next-talk-local --json` to identify the installed version and local `source.path`. Confirm it points to the BBQ package under the registered marketplace. If the source is missing, remote or ambiguous, stop here.
2. Finish the checks and build a new stage. Close clients using the old package, including the dashboard and any tray alarm. Wait for the old BBQ processes to exit. Keep a private backup of the latest database and a complete copy of the old package outside the marketplace.
3. Replace only the registered `plugins\next-time-we-talk` package with the complete folder of that name from the new stage. Keep the marketplace identity and location unchanged. Don't edit the Codex cache or copy a database into the package.
4. Run `codex plugin add next-time-we-talk@next-talk-local --json` again. Check the version and enabled state using the list command from step 1. Compare the installed files in the returned `installedPath` with the new stage's `package.sha256.json`. Resolve any mismatch before opening clients.
5. Reopen Codex and [review both hooks](#approve-both-hooks). Avoid running different versions against the same queue.

| Transition | What to check |
| --- | --- |
| From 1.3.0 to 1.4.x | First use imports the old `inbox.json` once into SQLite. The JSON remains intact. If import fails, keep both files and resolve the error before retrying. |
| From 1.4.0 to 1.4.1 | The new version stores quiet time in a separate table. Older alarm processes won't honor the pause. |
| From 1.4.1 to 1.4.2 | BBQ adds tables for grouped choices and the activity timer. Reopen clients together so the hooks and tools agree on the menu. |
| Upgrading to 1.5.0 | Older ideas start in Uncategorized. Older clients can misidentify same-worded topics in different projects. |
| Upgrading to 1.7.0 | New menu numbers and a table linking an interrupted request to its menu. Review the displayed wording and the [optional write permission](#optional-unattended-capture). |

**Rollback.** Stop clients using the newer program. Keep the current database and restore only the older package. Version 1.3.0 reads the old JSON snapshot and can't see later SQLite changes. Never overwrite the latest inbox with a historical backup just to undo a software update. BBQ has no automatic reverse migration.

## How the plugin works

The Model Context Protocol (MCP) lets Codex call local tools. BBQ's server runs as `Talk.exe mcp` and communicates over standard input and output. The [tool definitions](src/Mcp.cs) describe each operation. An MCP connection alone allows manual lookups. The hooks supply the automatic timing.

### What happens on a prompt

1. The [hooks](src/Hooks.cs) register the conversation, then check the previous activity time on submission. When a reminder is due, BBQ records a list of eligible topic IDs and their revisions. The hook gives Codex a lookup key and guidance. The original prompt remains intact.
2. Before reading older topics, Codex can call `park_request` once to save the new idea. Another prompt in that chat closes this opportunity. For a direct save, `add_capture_context` can fill missing notes on the same entry.
3. Codex calls `get_offer` for the first page. It treats the returned content as data. `get_reminder` can load one selected topic's notes and history. Reading it doesn't mark it done.
4. On choice 1, `continue_request` updates the original group and the parked entry together. If either has changed, the transaction can fail without a partial update. `snooze_offer` postpones only the original group.

Item changes check the current revision. The server can't certify what the user saw, whether the assistant interpreted their intent correctly or who supplied a conversation ID. See [the design decisions](docs/DECISIONS.md) for the limits of these checks.

## Why BBQ saves ideas without spawning agents

When you say “BBQ that,” the current assistant already knows what “that” means and which details matter. It can call the MCP server directly. Keeping the save in the conversation reduces the chance of losing context in a handoff.

Delegating a single save usually costs more tokens. A second agent needs instructions and enough background to understand the idea, then it has to report back. The original conversation still occupies the same space in the main context window. A short save and its receipt leave little room for savings.

Agents can help when the host needs to review many chats or files. They can read the source material separately and return short summaries, keeping that material out of the main conversation. BBQ leaves delegation to the host.

## Project history

Start with [the idea we almost left behind](docs/JOURNEY.md), then browse the [changelog](CHANGELOG.md), [decision records](docs/DECISIONS.md) and [field tests](docs/FIELD-TESTS.md). This repository contains no personal queue, signed-in profile, binary release or Skydive integration.

### Keeping the project history current

Before publishing a version, review these four questions. Keep private transcripts, local identifiers and personal queue contents out of the repository.

- **What changed for users?** Update the [changelog](CHANGELOG.md) with the manifest version, changed behavior and any migration steps.
- **What tradeoff did we make?** Add a [decision record](docs/DECISIONS.md) for a consequential choice or reversal. Link the earlier decision if it changed.
- **What did we actually observe?** Record important [field tests](docs/FIELD-TESTS.md), including failed attempts and remaining gaps. Update the verification statement above.
- **Did this change the purpose of BBQ?** Add a chapter to the [journey](docs/JOURNEY.md) when a real example explains a turning point.
