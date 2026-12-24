# Changelog

[Read the story](docs/JOURNEY.md) · [Decision records](docs/DECISIONS.md) · [Field tests](docs/FIELD-TESTS.md) · [Upgrade and rollback](README.md#data-and-upgrades)

Backburner Queue (BBQ) brings saved ideas into later Codex conversations. Versions below follow the plugin manifest. The public source milestones from 1.3.0 through 1.7.0 share a local commit date of December 23, 2026.

**Upgrading?** [Review both hooks](README.md#approve-both-hooks) after a package change. If you're coming from 1.3.0 or earlier, [read the migration and rollback notes](README.md#data-and-upgrades) first. On rollback, keep the latest SQLite database. Versions before 1.4.0 read the old JSON file, which lacks later changes.

## Unreleased

- Added the [project story](docs/JOURNEY.md), [design decisions](docs/DECISIONS.md) and [field reports](docs/FIELD-TESTS.md), including how to repeat the 1.7.0 command-line experiment. Documentation only. No permissions changed.

## 1.7.0

**Your current request moves to the top of the menu.** Choosing option 2 used to postpone the list. In 1.7.0 it opens **Explore BBQ**. Follow the wording you see in older chats.

1. **Continue your request.** Resume the project you came to work on and postpone the entire older list for two hours.
2. **Explore BBQ.** Choose a saved topic. Asking about it leaves it pending.
3. **Open the dashboard.** Browse the queue in a local window.

When reminders interrupt a new project, Codex can save a summary before showing the menu. Choice 1 moves that temporary entry into history. The other choices leave it pending. If someone changes the entry while you decide, BBQ can cancel the whole update.

The assistant now gets guidance to record background and open questions when saving ideas. It can retrieve those details and the source conversation ID for one selected topic. Initial previews leave out the notes.

**Using a noninteractive client?** An automatic save can fail if Codex can't ask for approval. Review the [optional permission for this one operation](README.md#optional-unattended-capture).

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/f6b2307a48667ddbed7e50a025aa1a1e31b8662a) · [Live CLI comparison](docs/FIELD-TESTS.md#lantern-loop)

## 1.6.0

- **Done at the bottom now closes the dashboard.** To finish work, select a topic and use **✓ Done** on that row. You can restore it from history.
- Added a flat **Master queue** and an expandable **By project** view. Drag a topic to a project in the sidebar or reorder whole projects without rearranging the master list.
- Removed the dashboard snooze button. Timed entries show how long is left. You can still postpone work in chat.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/2fd874425a35f0e8f5c3615db048b5b028b87306)

## 1.5.2

- Drag topics and review suggestions into your preferred order, or move them with the keyboard. Each list remembers its order after the dashboard closes. Sorting the window leaves chat reminders on their existing schedule.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/42d8c8220d71f5f16539af123e077f2840689245)

## 1.5.1

- Added **Analyze Chats**. On request, an assistant with access to your conversations can look for unfinished work and explain its suggestions.
- Added a bell on the dashboard for reviewing suggestions. **Add to BBQ** creates a pending topic. **Ignore** records your decision. The chat that proposed the work can check what you decided.

[Guide](https://github.com/DirkTheMerc/mcp-bbq/commit/c1ac77b17557a56ad446ca76d38d818d5e386eca) · [Alerts](https://github.com/DirkTheMerc/mcp-bbq/commit/950f55e91e879d2d5891c49a49eba626c004eb13)

## 1.5.0

- Introduced the **Windows dashboard**. Browse, search and organize work locally without posting the entire list in chat. Use **Copy reference** to ask about one entry.
- Added projects and counts. Older entries start in **Uncategorized** until you move them.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/fa47b7087d7e7a1872949d2ad3d89dd3ea8409dc)

## 1.4.2

- One heads-up now covers all topics ready for discussion. See three titles first, seven more on request and then ten at a time.
- Postponing the list includes unseen pages. Ideas added afterward keep their own schedule. Saving a new topic can leave the two-hour inactivity clock running.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/9eeb80f3cb021a320956abd040282ed92eab47f2)

## 1.4.1

- Asked Codex to show the reminder choices up front and wait. Previously, the question could appear after a long answer.
- You can silence automatic reminders in all chats and suppress tray alerts until local midnight or another specified time.

[Opening](https://github.com/DirkTheMerc/mcp-bbq/commit/4a702b3c067f14ac8f77153e7efe9842c9509c6c) · [Pause](https://github.com/DirkTheMerc/mcp-bbq/commit/39022ece98e08ba6e28794a84fe921c5e73c92b2)

## 1.4.0

- Introduced searchable history. Ask about a topic you used yesterday, restore a dismissed idea or postpone a reminder in conversation.
- Added reminders when returning after two hours away, muting for a single chat, specific deadlines and an optional Windows tray alarm.
- **Data change.** BBQ imports the old JSON inbox into a local SQLite database once. The original file stays on disk and receives no later database updates.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/fc717d14cdd1040d5619073cd4b806d85e01b6bd)

## 1.3.0

- First version in the public repository. BBQ checks for reminders when you submit the first message of a new conversation. The assistant retrieves saved text through a separate tool call.
- Kept the original installation name, `next-time-we-talk`, so existing users could update the same plugin.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/4eb7bf7044cc36589f5fa990d15da9724031c98f)

## Earlier local builds

These milestones come from local development records predating the public source history.

- **1.2.0** introduced the Backburner Queue name locally. The default setup checked for topics when a conversation opened. Listening for submitted prompts was optional.
- **1.1.0** preserved case differences such as `Ab7` and `aB7`. To prevent premature dismissal, the local inbox handled acknowledgment and the assistant lost its direct dismissal tool.
- **1.0.0** introduced a persistent local inbox under the name **Next Time We Talk**. [Early experiments](docs/FIELD-TESTS.md#early-experiments) explain why finding the reminder in storage was only the first step.
