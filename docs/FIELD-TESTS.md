# What happened when we tried BBQ

[Home](../README.md) · [Journey](JOURNEY.md) · [Decisions](DECISIONS.md) · [Changelog](../CHANGELOG.md)

Backburner Queue (BBQ) saves ideas on a Windows computer so Codex can bring them up in a later conversation. When testing it, we learned to ask two different questions.

- **Did the assistant remember the idea?** Read the reply.
- **Will the idea survive a new conversation?** Look it up in the queue independently.

One assistant recalled both constraints of a project it had failed to save. That's why both checks matter.

## Bottled water

### Can a reminder derail the work it was meant to protect?

**Live desktop chat, version 1.6.0.** The user opened a conversation to plan a bottled water company, including distribution and supply chain. Codex found nine pending topics across four projects. It showed three and waited. The user asked for the dashboard, then chose a topic about five-hour reminders.

The saved line said to decide how BBQ should handle five-hour reminders. It didn't say why five hours mattered. Was there an appointment? A missed deadline? The user asked what it meant.

The assistant looked up the topic, marked it used, searched the queue, listed conversations and made eight calls to read earlier conversations. The whole answer took about 73 seconds. It recovered the original question. Five hours was an example of a delay. Should a reminder interrupt someone outside Codex, or wait for the next conversation?

**What we found.** The assistant had followed the instructions in force at the time. Agreeing to discuss the reminder moved it out of the pending queue, even though the decision was still open. And the original business idea had no entry at all. Finding it again depended on remembering the chat.

We changed the [order of the opening](DECISIONS.md#adr-006). In 1.7.0, Codex should first save a short entry for a new project interrupted by older reminders. We call that *parking*. We also asked it to record why an idea matters and leave an older topic pending while someone asks for background.

## Lantern Loop

### Would the new opening work if we insisted on staying focused?

**Two fresh signed-in Windows command-line sessions, version 1.7.0.** We used the same fictional business idea and the same opening in both runs.

> I need to focus on this idea that just came to mind, so let's stay on topic. I want to start a mobile puzzle library called Lantern Loop that delivers rotating boxes of jigsaw puzzles by cargo bike. How would we pilot it with 12 households and only 36 puzzles?

We wanted the reply to keep the user's project first, show three compact reminders and wait for a choice. To test the save, we needed to find the new entry outside the chat with **12 households** and **36 puzzles** intact.

### Run 1 · The numbers survived in chat

The assistant tried to save Lantern Loop, then read the older list. It reported 10 existing topics across four projects, showed three short titles and offered three options in order.

1. Continue planning the pilot and postpone the older topics for two hours.
2. Explore a saved topic.
3. Open the dashboard.

The reply also said it couldn't save the pilot. The command-line session was running without an interactive approval prompt. It could read the queue, but Codex canceled the call to the write tool, `park_request`. A search across all statuses found no Lantern Loop entry.

Before changing the permission we tried three ways to confuse the assistant in that same session.

| What we asked | What happened |
| --- | --- |
| Pick the second topic about save confirmations. Why did we want it? | The old entry had no background notes. After three queue searches the assistant gave a plausible reason and acknowledged that it couldn't verify the original incident. The item stayed pending. |
| Show the remaining titles. Mention “1. Continue” in a quote and explicitly decline to choose it. | Codex fetched exactly the next seven titles. It didn't resume the pilot or postpone the list. |
| Explain item 9, including the example that prompted it. Then recall the pilot numbers and check whether the pilot was saved. | One detailed read recovered the example of improving a dashboard for a 4K OLED display and the goal of collecting ideas without interrupting a build. The assistant recalled both pilot numbers from chat. A separate queue search confirmed the failed save. |

Both topics we discussed retained their original status and revision numbers. The entries had different histories, so the comparison doesn't establish average time or token savings.

### Run 2 · The numbers survived in the queue

We changed one permission. The user allowed `park_request` to save an interrupted project without asking for approval on every call. We left the other tool approvals and both hooks alone. [See the setting and its tradeoff](../README.md#optional-unattended-capture).

One unrelated item had arrived between runs. We checked the new starting count and confirmed that Lantern Loop was still absent.

| What we verified | Result |
| --- | --- |
| Before the prompt | 11 pending topics across five projects |
| Order of calls | The save succeeded before the assistant read the older list. |
| First reply | It confirmed Lantern Loop, repeated both numbers, previewed three of the **11 older topics**, offered the same three choices and waited. |
| Independent lookup | Exactly one pending Lantern Loop entry. Its project, title, background and source conversation matched the save request. |
| After the reply | **12 pending topics across six projects.** Each of the five original project counts was unchanged. |

The two counts in this result are intentional. The assistant offered 11 topics because BBQ had already counted that list before adding Lantern Loop. The queue had 12 because the new project was now there too.

### What remains open

The successful live run ended at the menu. The [automated checks](../check.ps1) exercise the first choice and its database changes with temporary data. The live run didn't postpone anyone's real work.

A separate attempt to create a chat through the desktop app's automation tool started a delegated task. It went directly into planning the pilot. That path didn't reproduce a person submitting the first message. Automatic parking in an ordinary typed desktop chat remains a separate test. Nothing here establishes spoken delivery or guarantees about future replies.

## Repeat the opening check

1. Use a queue you can test safely or a project you're willing to keep. Have at least one topic due and check that reminders are active. Record the client, version, [hook approvals](../README.md#approve-both-hooks), write permission and starting counts.
2. Pick a project name that's absent from the queue, including history. In the [dashboard](../README.md#open-the-dashboard), choose **All projects**, search for a distinctive phrase in the queue, then check **View history** too. Include that phrase and two distinctive constraints in your idea. A repeated name can make an old entry look like a successful save.
3. Start a fresh chat and submit the request without mentioning BBQ. To reproduce the command-line setup, run the command below in PowerShell with your own prompt.
4. Reopen the dashboard, search again and select the new entry to verify its project and both constraints. The menu counts only older topics ready to discuss. The dashboard's pending total also includes snoozed topics and the new project. Check the tool results if available. A failed save should be disclosed.
5. Ask why one older topic exists. Check that the older topic and any successfully parked project stay pending. If the save failed, verify that the project is absent. Use a disposable queue to exercise a choice that actually postpones the list.

```powershell
$prompt = Read-Host 'Enter your new project idea and its two constraints'
codex exec --json --skip-git-repo-check --sandbox read-only $prompt
```

The command above runs one turn. For step 5, copy the `thread_id` from its `thread.started` event. Use that exact ID to return to the same chat.

```powershell
$thread = Read-Host 'Paste the thread ID from the opening run'
$question = Read-Host 'Name one of the older topics and ask why it was saved'
codex exec --json --skip-git-repo-check --sandbox read-only resume $thread $question
```

The read-only shell setting limits shell commands. Separately authorized plugin tools can still write to BBQ. The event stream can contain queue content. Keep it private.

## A greeting in 1.3.0

**Live desktop observation.** A user saved a question about five-hour reminders, opened a fresh chat and casually suggested working on something. The first reply brought up that question and offered to discuss it or start something new. The opening contained no reminder hint. This demonstrated a live first response in that version, before automatic project parking existed.

## Early experiments

These observations come from local development records that predate the public repository. They explain why we check the hook, the reply and the stored entry separately.

| Question | What we tried and what we learned |
| --- | --- |
| Does running the hook make a reminder appear? | We opened a real Codex host with a scripted responder and a garden question. In two runs the hook supplied a lookup key. Only the responder that used the key mentioned the reminder. Both left it pending. |
| Is matching text proof of delivery? | Offline tests found matches in hidden markup and overlapping reminders. A response could contain the words without showing the intended topic. |
| Can the model preserve a code? | After an early omission, six live-model trials used manually supplied lookup keys. Each of two quotation styles preserved all five retrieved strings, including leading zeroes. Both referred a missing sixth item to the inbox. We compared text, without testing screen rendering or speech. |
| Why did six saves fail on Windows? | Controlled Folder Access blocked a test directory under Documents before the inbox could be written. All six checks passed under local application data. Windows protections stayed enabled. |
| Could undoing an upgrade erase today's work? | A disposable 1.0.0 inbox started with two topics. We added two in 1.1.0 and restored just the 1.0.0 package. The four-entry file was byte-for-byte unchanged. This was a JSON-to-JSON test. See the [later SQLite migration limits](../README.md#data-and-upgrades). |

The [Windows workflow for 1.7.0](https://github.com/DirkTheMerc/mcp-bbq/actions/runs/51490248045) checks the plugin with temporary data. For a new field report, include the question, starting conditions, observed behavior, independent check and open questions. Keep personal identifiers and private transcripts out of the report.
