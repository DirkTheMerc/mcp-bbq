# The idea we almost left behind

[Home](../README.md) · [Versions](../CHANGELOG.md) · [Decisions](DECISIONS.md) · [Field tests](FIELD-TESTS.md)

One of our tests began when we asked Codex, an AI assistant, to help us plan a bottled water company. Where would the water come from? How would they get bottles into stores?

Before we got to distribution, Codex brought up an old question about a five-hour reminder. A few messages later we were discussing whether an alarm should go off even when Codex was closed. The water company was still there in the first message, if anyone remembered to scroll back.

We'd built a reminder that could make you forget what you came in to do.

The software behind that interruption is **Backburner Queue**, or **BBQ**. It's a Windows plugin for Codex that lets you put an idea aside in one conversation and pick it up in another. Today, when BBQ interrupts a new project, it asks Codex to save the project first. If the save succeeds, you can come back to the business plan even if you spend the rest of the chat talking about alarms.

To understand why we were so pleased the interruption worked in the first place, it helps to go back to a much smaller request.

## “Remind me next time we talk”

Imagine you're working with an assistant on a video game. You're halfway through fixing the inventory when you realize the same code could let players trade equipment. You want to finish the fix while you still have it straight in your head.

> Remind me next time we talk to look into letting players trade equipment.

You finish the fix. Tomorrow you open a fresh chat about designing a map. Will the assistant remember to ask about trading?

We called the first version **Next Time We Talk**. It had a local inbox and a program that could save and retrieve entries. Codex could call that program through the Model Context Protocol, or MCP, a standard way for an assistant to use tools.

We could start the program early. We could ask Codex what was in the inbox. But when we asked about the map, the program would be sitting there waiting for Codex to call it. If you had to remember to check the list, we'd handed the hardest part of the job right back to you.

Codex gave us two useful signals called *hooks*. One tells a plugin when a conversation starts. The other runs when you send a message. Together they let BBQ recognize the first real message in a new chat and ask Codex to check the queue before answering. Your original message still goes to the assistant.

We tried a narrower version, too. By then the project had a new name, **Backburner Queue**. The default setup in our local 1.2 build checked for topics as the chat opened. That kept it out of the stream of later messages. But startup alone couldn't tell us when someone actually sent a request. For [the first public version](../CHANGELOG.md#130), we returned to using both hooks. That choice means the second hook sees each submitted message, even when it has no reminder to offer.

For the test, we gave Codex as little help as we could. We opened a fresh chat with a casual invitation to work on something. We didn't mention the queue or hint at a topic.

Codex brought up a question we'd saved while developing BBQ. If someone says “remind me in five hours,” should the computer interrupt them at the five-hour mark, or should the assistant wait until they come back? Codex asked whether to take up that question or start something new.

That's how a question about five hours kept turning up in otherwise unrelated conversations. It was one of the ideas we used to find out if the whole thing worked.

## When can you cross something off?

In early experiments we looked for the reminder's words in the assistant's reply. A match seemed like a reasonable signal to clear the entry. Then a test found the words inside markup that a reader wouldn't see. A short reminder could also match part of a longer one. Clearing either entry on that evidence could lose someone's work.

Another test brought back a pickup reminder without the pickup code. Imagine arriving at the locker with that reply.

We kept the full entry available for inspection. We also stopped treating a match as a reason to clear it. Later, when we added the ability to act on a topic in conversation, we would have to answer a harder question. Does choosing to talk about something mean you're done with it?

## What if there are a hundred reminders?

Once the first message worked, we tried to picture living with it. Imagine the assistant reading a hundred ideas back to you every time you opened a chat. How long before you'd switch the whole thing off?

Once, a reminder landed at the end of a long answer. By the time the reader reached the choice, the assistant had already started the work it was asking about. So we asked Codex to offer a choice up front and wait. We settled on a single heads-up with three topics. Ask for more and you get another seven to make ten, then ten at a time. One “not right now” puts the whole list aside.

We also wanted to distinguish a new chat from a conversation you were in the middle of. In an existing chat, two hours of inactivity became a reason to check again on the next message. We wanted to be able to save an idea along the way without starting that wait over. If 49 minutes had passed, adding an idea should leave 71 minutes on the clock.

## We started using BBQ to build BBQ

As we built BBQ, its creator suggested a soft limit of 20 pending ideas for personal use. A long list might eventually become a place where good ideas went to disappear. Codex took that as a request to build the limit. What the creator wanted was to **put the idea of a limit in BBQ** and get back to work.

Then came another idea. Could a successful save have a recognizable confirmation? It should be easy to tell the difference between discussing a change and actually putting it in the queue.

These were two separate pieces of work for the same project. The next time we sat down to improve BBQ, we'd want to see them together. Mixed in with unrelated work from other conversations, they'd be easy to miss.

Think back to the game. If you also wanted to explore player-owned shops, here's how you might want to find those ideas a week later.

```text
My game
    Let players trade equipment
    Explore player-owned shops

BBQ
    Would a personal limit of 20 ideas help?
    Make a successful save easy to recognize
```

That simple grouping changed the question from *what did I ask you to remember?* to *what could we work on next for this project?*

## Why the dashboard mattered

Project groups made the list easier to understand. They also exposed an awkward way of using an AI assistant. Suppose you vaguely remember the save confirmation idea. You'd recognize it on sight, but you can't recall the words to search for. How many pages should the assistant read back while you look?

Every page uses tokens, the units of text a model processes. That text also occupies part of the conversation's *context window*, the limited space the assistant has for the code, decisions and discussion it needs to keep working. We already had all the entries in a database on the user's computer.

That's when BBQ's creator suggested giving the queue its own window. What if you could just say **“Show me the dashboard”**?

That became a Windows application you can open from a Codex chat or a local command line. You can leave your conversation where it is, open a project on the left and scan its titles. Select the one about confirmations and read the background. If that's the one you want, click **Copy reference**. Paste the result into chat as its own message. It looks like `BBQ item` followed by a long identifier. Codex can look up just that entry, and you can ask, “Why did I want a confirmation?”

![The BBQ window with a sample project expanded, a topic selected and its notes visible below the list](dashboard.png)

The dashboard and the tools Codex calls use the same local queue. Move a topic in the window and Codex can find it under its new project the next time it looks.

The assistant spends a small amount of context on a launch request. You can then spend ten minutes browsing, searching and rearranging the list without asking the model to generate another word.

Having a window also gave us somewhere to put questions. If an assistant reviewing old chats thinks an idea belongs to a project, it can propose it for review. You can open the bell, see the reason and choose **Add to BBQ** or **Ignore** before the suggestion joins your work.

Then someone clicked **Done**.

They were finished looking at the dashboard. The button could finish a reminder. Now the bottom button closes the window. To finish a topic, select the row. The green **✓ Done** appears beside the thing it changes. That click moves the topic out of the pending list. You can still find it under **View history** and choose **Restore**.

## Back to the water company

That brings us back to the bottled water company. We were using version 1.6.0. The user saw three of nine topics, asked to open the dashboard and picked the five-hour question. They wanted to know what they'd been thinking when they saved it.

It took the assistant eight calls to read through earlier conversations and find the original discussion. That was a useful bit of detective work for a question that could have been answered with a sentence in the original entry. *Five hours was an example. Decide whether a timed reminder should interrupt someone outside the chat.*

By then, the assistant had already moved the reminder into history. Our instructions at the time treated agreeing to talk as accepting the reminder. The person was still trying to understand the question. And if they closed the chat right then, where would they find the water company in BBQ?

We changed what happens **before** the assistant presents a choice.

In 1.7.0 we ask it to give a new project a short title and save enough background to pick up the thread. We call this *parking* the request. The new entry lives in the same queue, but BBQ has already counted the older topics for this particular menu. That leaves three clear paths.

1. **Continue with the water company.** Put all nine older topics, including those on later pages, aside for two hours and move the new entry into history while you work on the original request.
2. **Explore a saved topic.** Leave the water company in the queue. Asking what a reminder means leaves that reminder pending too.
3. **Open the dashboard.** Look around before you decide.

Would the assistant actually save the new idea, even if we asked it to stay on topic?

## Twelve households, thirty-six puzzles

We opened a fresh command-line session with a plan for **Lantern Loop**, a mobile puzzle library. A cargo bike would deliver rotating boxes of jigsaw puzzles. How could we run a pilot for 12 households with only 36 puzzles?

We deliberately asked the assistant to stay on topic in both runs. Both times, it still offered the three choices before doing any planning.

On the first run the assistant wrote a useful summary. But the reply included a warning. It couldn't save Lantern Loop. Codex needed someone to approve the write, and this way of running the command line had no way to ask.

For the second run, we gave one tool permission to save an interrupted project and tried the same opening again. Then we checked the queue ourselves.

There were eleven earlier topics. Now there was a twelfth. Under **Lantern Loop** we found the cargo bike, the rotating boxes, the 12 households and the limit of 36 puzzles.

We stopped there. We didn't have to finish planning a delivery route to know what had changed. This time we could close the conversation, forget the name of the chat and still find the idea tomorrow.

[Compare the two runs](FIELD-TESTS.md#lantern-loop) · [Read about the permission](DECISIONS.md#adr-007) · [Try BBQ](../README.md#try-it)
