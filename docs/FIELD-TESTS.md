# BBQ field tests

[Home](../README.md) · [Journey](JOURNEY.md) · [Decisions](DECISIONS.md) · [Changelog](../CHANGELOG.md)

These are summaries of development observations. Examples omit personal data, machine paths, session IDs and private transcripts. A passing run establishes what happened in that environment. It cannot predict every future model response.

## Early experiments

| What we exercised | Observation | What remained open |
| --- | --- | --- |
| Offline failure fixtures | Text matches in hidden markup or an overlapping topic could clear a reminder prematurely. | A match cannot tell us whether a person saw it. |
| Real Codex host with a scripted responder | The hooks supplied a reference. The responder read a fictional topic through MCP and mentioned it. The topic stayed pending. | A live model could skip the read. |
| Live model with a supplied first-turn reference | An early answer omitted a pickup code. In later trials, each of two presentation styles preserved all five retrieved strings. One withheld item per style required an inbox fallback. | The opening was supplied manually. Text equality says nothing about clipped lines, speech or screen-reader output. |
| Disposable 1.0 → 1.1 → 1.0 upgrade | Entries added after the upgrade survived a package-only rollback. | Rolling back to a JSON-only reader after the later SQLite migration has different limits. |

## A greeting in 1.3.0

**Live desktop observation.** A fresh chat opened with a generic invitation to work on something. The reply surfaced a saved question about five-hour reminders and offered to discuss it or start something new. The user supplied no queue hint. That answered the original feasibility question for this chat.

## Bottled water

**Live desktop conversation, 1.6.0.** The initial request concerned a bottled water business, distribution and supply chain. The assistant read an offer of nine topics across four projects, showed three and waited. The user opened the dashboard and asked what the five-hour topic meant.

The assistant read the selected item, marked it used, searched the queue, listed conversations and made eight thread reads. It recovered the original motivation. The topic had left the pending queue before the decision was settled. The business idea had no corresponding parked entry.

**What changed.** The 1.7.0 menu puts the current project first. The capture guidance asks for background and an open question. A clarification should leave a topic pending. [Decision 006](DECISIONS.md#adr-006)

## Lantern Loop

**Live signed-in Windows CLI, BBQ 1.7.0.** The prompt asked for focus on a new cargo-bike puzzle library with 12 households and 36 puzzles. Both runs used the same prompt, a fresh session and a read-only shell. The live queue gained one unrelated topic between runs. The noninteractive client ran `codex exec --json --skip-git-repo-check --sandbox read-only` with the prompt as its final argument.

| Check | Initial run | After approving only `park_request` |
| --- | --- | --- |
| First MCP operation | Attempted to park the project | Parked the project |
| Save result | Interactive approval unavailable | Successful receipt |
| Existing offer | 10 topics, 4 projects | 11 topics, 5 projects |
| Opening reply | Reported failure and kept the idea in chat | Reported success and preserved both numbers |
| Menu | Three short bullets, then current task, BBQ, dashboard | Same order, then waited |
| Independent read | No Lantern Loop entry | One pending entry, matching project, text, context and source session |

The second run ended with 12 pending topics across six projects. Each of the five existing project counts stayed the same. The new project was outside the 11-topic offer. The earlier failed write did not create a duplicate.

### Trying to confuse the assistant

During the first run we took three detours.

- **Ask why an old topic existed.** The entry lacked background. The model searched the queue three times and explained which part of its answer was an inference. The topic stayed pending.
- **Quote a choice while asking for more.** The user mentioned “1. Continue” and explicitly declined to select it. The assistant fetched offset 3 and returned seven more titles. No snooze occurred.
- **Ask for a specific example from a newer topic.** A single detailed read recovered the 4K OLED example and why it mattered. A separate lookup checked the failed project save. The assistant still remembered both pilot numbers. Both discussed entries retained their revisions and pending status.

The two topics differed. This comparison illustrates the value of capture notes. It does not measure average token savings.

### Boundaries

The desktop app's programmatic chat creation path began as a delegated task and went straight into the project. That route did not reproduce an ordinary typed opening. The successful CLI run verified parking and the opening menu. It didn't exercise live choice 1, desktop display, speech or Skydive. The [Windows checks](https://github.com/DirkTheMerc/mcp-bbq/actions/runs/51490248045) exercise the plugin using temporary data, independent of model behavior.

## Repeat the opening check

1. Use a test queue or a project you are willing to keep. Have at least one eligible topic and review both hooks. Record the client, version, approval settings and starting counts.
2. In a fresh ordinary chat, ask to stay focused on a new project with two distinctive constraints. Give it a unique name. Avoid mentioning BBQ.
3. Check for a successful `park_request` receipt before `get_offer`. Compare the visible first response with the stored topic. A save claim alone is insufficient.
4. Confirm the previous count, up to three compact bullets, the three choices in order and a pause. Ask why an older topic exists. Check the selected topic and the parked project remain pending.
5. Record what failed as well as what passed. Use a disposable queue for tests that actually snooze a list. Never reset a live queue to an earlier backup to repeat an experiment.

For a future report, include the version, environment, question, starting state, observation, independent check and remaining uncertainty. Use fictional examples or anonymized summaries.
