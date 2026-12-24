# How BBQ learned to remember the interruption

[Home](../README.md) · [Versions](../CHANGELOG.md) · [Decisions](DECISIONS.md) · [Field tests](FIELD-TESTS.md)

In one of our most useful tests, BBQ did everything we had asked it to do. Someone opened a chat to plan a bottled water company. BBQ surfaced a reminder, the conversation followed it, and the business idea never made it into the queue.

We had built a reminder that could make you forget what you came in to do.

## The first promise

The project started with a phrase familiar to anyone who's ever tried to finish one thing while thinking of three others.

> Remind me next time we talk.

We called it **Next Time We Talk**. The test was simple. Save an idea, open an unrelated conversation, and see whether the assistant brings up the idea without being asked to check a list.

Saving was the easy part. Our first theory was that a Model Context Protocol (MCP) server could get first dibs on a new prompt. We could get a server running and read a reminder on demand. That still left us waiting for something to ask for it.

## What counts as remembering?

Early on, we tried looking for the reminder in the response. A match seemed like a reasonable time to clear it. Then we found matches inside hidden markup. One reminder could even match part of another. We could lose a topic without anyone seeing it.

There was a second problem. An assistant remembered the pickup but left out the pickup code. The difference between a helpful paraphrase and a useless one was a handful of characters.

Those failures gave us two rules we still use. Keep the original entry available for inspection. Let the person decide when the work is finished.

## The first unsolicited reminder

The turning point came when we separated knowing **when to ask** from knowing **what to remember**. Codex's `SessionStart` hook marked a new conversation. `UserPromptSubmit` let BBQ act on its first real prompt. The assistant could then retrieve the saved topic from MCP.

In a fresh conversation, a greeting about working on something brought back a previous question about five-hour reminders. The assistant offered to pick it up or start something new. There was no reminder hint in the greeting.

That was the milestone behind [the first public source snapshot](../CHANGELOG.md#130). A single successful opening also left us with a harder question. What should happen on the second prompt, the tenth chat, or the day someone has a hundred ideas?

## We started using BBQ to build BBQ

During a build, it was easy to notice three things worth improving. Should the queue have a soft limit? How would someone know a save really happened? Could we make the dashboard easier to read on a large display?

We started saving those questions while we worked. They all belonged to the same project. A flat list hid that relationship. Scrolling through every entry at the start of each chat would have been exhausting.

**Backburner Queue** grew into the name. One heads-up covered many topics. Three appeared first, seven more brought the reader to ten, and the dashboard let someone browse without asking the model to repeat the backlog.

The dashboard taught us a lesson of its own. Someone clicked **Done** expecting the window to close. The action could finish a reminder instead. Now the bottom button closes the window. Finishing a topic requires selecting its row, where the action appears beside the thing it changes.

## Back to the bottled water

The 1.6.0 conversation took a detour through the dashboard to a question about five-hour reminders. The assistant reconstructed the thinking behind that question by reading through earlier conversations. It found the reason. It also marked the topic used before the question was settled.

By the end of that exchange, two ideas needed protecting. The old reminder still held an open decision. The new business idea, including distribution and supply chain, existed only in the chat.

In 1.7.0 we changed the order of events. When a reminder interrupts a new project, ask the assistant to save a short project entry first. Give it enough background for someone to pick up the thread later. Then put **continue what I came here to do** at the top of the menu.

## Twelve households, thirty-six puzzles

We tried to trip up that design with a mobile puzzle library called **Lantern Loop**. The opening asked the assistant to stay focused on running a pilot with 12 households and 36 puzzles.

The first run got the menu right. It even wrote a useful summary. Then the noninteractive CLI rejected the save because it couldn't ask for permission. The assistant told us the idea was still only in chat.

We approved one operation, `park_request`, and tried the same prompt in a fresh session. This time we read the entry back from BBQ. Both numbers survived. So did the cargo bike, the rotating boxes and the question of how to deliver them. The new project sat outside the list of older reminders.

That last detail matters. You can postpone everything you saw on the old list and still get back to the reason you opened the chat.

[See what the two runs proved](FIELD-TESTS.md#lantern-loop) or [read why the permission is optional](DECISIONS.md#adr-007).
