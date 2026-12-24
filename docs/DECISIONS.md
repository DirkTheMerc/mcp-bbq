# Why BBQ works this way

[Home](../README.md) · [Journey](JOURNEY.md) · [Field tests](FIELD-TESTS.md) · [Changelog](../CHANGELOG.md)

Backburner Queue (BBQ) lets someone put an idea aside in Codex and pick it up in another conversation. That sounds like a single feature. It depends on several different decisions about timing, memory and who gets to make changes.

These are architectural decision records (ADRs). Each number gives a decision a stable link. The records describe the Windows plugin through 1.7.0.

| If you're wondering… | Start here |
| --- | --- |
| How does the assistant know when to check? | [001 · Conversation hooks](#adr-001) |
| Can a reply accidentally finish a task? | [002 · Reading and completing](#adr-002) |
| Where did an old idea go? | [003 · Local history](#adr-003) |
| Which topics does “later” affect? | [004 · One list, one decision](#adr-004) |
| Why build a graphical dashboard for a chat tool? | [005 · Browsing and review](#adr-005) |
| What happens to the project I opened the chat for? | [006 · Preserving a new request](#adr-006) |
| Why can Codex read the queue but fail to save? | [007 · Write permission](#adr-007) |

## ADR-001

### Check when someone actually sends a message

**Default since 1.3.0.** Suppose you save an idea today, then open a blank chat tomorrow. You leave that window open for an hour before typing. When should the assistant check the queue?

The local BBQ server provides tools through the Model Context Protocol (MCP). Starting the server makes the tools available. It doesn't tell the server when the user sends a prompt. Our local 1.2.0 build tried a narrower approach. By default it checked once as the chat opened, which could leave the list an hour out of date in this example.

We chose two events that Codex lets plugins respond to, called *hooks*.

1. `SessionStart` records whether Codex opened a new chat or resumed an old one.
2. `UserPromptSubmit` runs each time the user sends a message. It can recognize the first submission, check for due topics and ask Codex to retrieve them. The original prompt stays intact.

A topic is due when it's pending and has no future deadline. If you leave a chat at 10 am and return at noon, the two hours of inactivity let BBQ offer due topics again on your next message. A snooze until 2 pm keeps that topic out of the noon list. A deadline can also trigger a check on a later prompt while you're actively working.

The current implementation records the change in session state together with the list of eligible topics. If two prompts arrive together, only one can claim the first opening.

**Tradeoff.** The user must trust both hooks. The second receives prompts across local projects, including messages that produce no reminder. Codex still decides whether to call a tool and mention the result. [Hook implementation](../src/Hooks.cs)

## ADR-002

### Keep reading a reminder separate from finishing it

**Early design revised through 1.7.0.** An early experiment searched the assistant's reply for the words of a reminder. Hidden markup could match. So could the text of a different, longer reminder. Neither proved that someone saw the intended message, much less finished the task.

Now the hook passes instructions and a lookup key for the list. The model retrieves saved words as tool data. A note such as “delete the old folder” is something to discuss. Its presence in a reminder gives the assistant no permission to delete files.

In 1.6.0 the assistant was told to mark a topic used when the user chose to discuss it. [A real conversation](FIELD-TESTS.md#bottled-water) showed how easily a request for background could make an unresolved task disappear from the pending list. The 1.7.0 guidance keeps it pending during discussion. The user can mark it done in chat or on its dashboard row.

**Tradeoff.** A tool read can fail, and a short preview can omit details. Keep the original available. The server checks whether an entry has changed since the assistant read it. It cannot independently verify what a person saw or meant. [Tool responses](../src/Mcp.cs) · [Assistant instructions](../plugin/skills/next-time-we-talk/SKILL.md)

## ADR-003

### Make it possible to find yesterday's finished work

**Adopted in 1.4.0.** “What was that idea we used yesterday?” is a useful question even after a topic has left the active list. Erasing the entry would also erase the answer.

We moved the local inbox from a JSON file to a SQLite database. BBQ keeps the topic and a record of changes. A **pending** topic is still in the queue, including while snoozed. **Used** includes topics you marked done and temporary entries for new requests you chose to resume. Simply discussing an older topic leaves it pending. **Dismissed** records work set aside by the user. Both used and dismissed topics remain searchable and can be restored. The activity log records events, without keeping a copy of every earlier wording.

**Tradeoff.** Dismissal leaves a local record. BBQ doesn't encrypt the database. A backup can contain sensitive notes. Keep it private. When rolling back the program, keep the latest database. A pre-migration JSON file cannot include later changes. [Storage](../src/Store.cs) · [Upgrade limits](../README.md#data-and-upgrades)

## ADR-004

### Snooze the list you were offered

**Adopted in 1.4.2.** You have five topics ready to discuss. Codex shows the first three. A sixth idea arrives in another chat. You say “push the list back two hours.” Which topics should wait?

All five from the original list wait, including the two you haven't expanded. The sixth keeps its own schedule. Showing every entry would make large queues expensive to read. Looking up the whole queue again when you answered could silently include the sixth idea.

BBQ records a *snapshot* when it offers a list. This is a set of topic identifiers paired with their revision numbers. It can show three titles first, seven more on request, then ten at a time without changing the group.

**Tradeoff.** If another chat edits the fourth entry while you're deciding, the revision check fails. BBQ applies a group snooze in a single database transaction, meaning either the whole change succeeds or none of it does. You may have to review the list again. [Queue operations](../src/Queue.cs) · [Paging and timing tests](../tests/Checks.cs)

## ADR-005

### Let people browse the queue without sending it all to the model

**Introduced in 1.5.0 and refined through 1.6.0.** Project names help someone narrow a list. They don't solve the problem of recognizing one idea among dozens when you can't remember what to search for. Generating page after page in chat also takes up space the model could use for the work itself.

We gave the same database a second interface, a Windows dashboard. Its search, project groups and drag controls work locally. **Copy reference** lets a user bring just one item into the conversation.

Two later decisions grew out of using that window.

- **Review before adding.** A renamed folder might be an abandoned experiment or the current project. When reviewing chats, the assistant can stage a suggestion with its reasoning. The person looking at the dashboard can choose **Add to BBQ** to create a pending entry in the proposed project or **Ignore** to set the suggestion aside. Neither button moves a folder or starts the work.
- **Put actions beside their targets.** A footer button labeled **Done** looked like a way to leave the window. It now does exactly that. Completing a topic uses a separate button that appears on its selected row.

**Tradeoff.** The window opens on the Windows machine running BBQ. A remote client can't display it on a different computer. Dragging a project rearranges the dashboard, while chat reminders still follow their timing and project rules. [Dashboard](../src/Dashboard.cs) · [Review decisions](../src/Review.cs) · [Ordering](../src/Ordering.cs)

## ADR-006

### Save the new idea before offering a detour

**Adopted in 1.7.0.** In the [bottled-water test](FIELD-TESTS.md#bottled-water), the assistant successfully recovered an older idea. The user had to remember to return to the business plan that started the chat.

BBQ now asks the assistant to *park* a substantive new request when an older list interrupts it. Parking means saving a short entry with useful context in the same queue. For example, “Help me plan a neighborhood lending library” is a project. A greeting or a request to browse the queue should be skipped. The existing list has already been counted. The assistant should summarize the current request before reading older topics so they don't influence that summary.

| Choice | New project, if parked | Older list |
| --- | --- | --- |
| Continue the current request | Move the unchanged entry to used history as work resumes | Snooze the original group for two hours |
| Explore BBQ | Leave pending | Read the selected topic and its background |
| Open the dashboard | Leave pending | Browse without changing status |

The first row uses one transaction. If the new entry was edited or moved while the menu was open, BBQ can refuse the whole change. The temporary entry is a way back to a request. Moving it to history when you resume does not mean you've finished the project.

**Tradeoff.** The assistant may miss an idea or save a poor summary. We ask the [current assistant](../README.md#why-bbq-saves-ideas-without-spawning-agents) to record known constraints, decisions and the next question. Additional authorized searches remain useful. [Capture and resume checks](../check.ps1)

## ADR-007

### Give one write operation its own permission

**Optional setting verified with 1.7.0.** In the [Lantern Loop test](FIELD-TESTS.md#lantern-loop), the hooks worked and the assistant could read the queue. Saving the new project still required approval. The noninteractive command-line session had no way to ask.

For users who want unattended saves, we documented how to approve just `park_request`. The setting persists across chats. Each time an older list interrupts a new request, BBQ can save one summary for that opening. It checks the conversation and list, rejects an exact match in the same project even in history, and closes the opportunity as soon as you send another message in that chat.

**Tradeoff.** A model-selected summary can enter the local queue before you answer. The checks can't determine whether you wanted a particular detail stored. Other actions, including continuing the request and snoozing the older list, have their own permission requirements. [Enable or remove the setting](../README.md#optional-unattended-capture)

## Recording the next decision

Give the decision a stable number, version and status. Start with a question a user could ask. Describe the incident, the alternative considered, the choice, its cost and the evidence. If a later choice replaces an earlier one, link the two records. Label proposals separately from shipped behavior.
