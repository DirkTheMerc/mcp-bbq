# Changelog

[Read the story](docs/JOURNEY.md) · [Decision records](docs/DECISIONS.md) · [Field tests](docs/FIELD-TESTS.md) · [Upgrade and rollback](README.md#data-and-upgrades)

Versions follow the package manifest. The source commits from 1.3.0 through 1.7.0 all carry the same local date, December 23, 2026. Links point to the changes that introduced or completed each milestone. The early local records predate the public repository.

## Unreleased

- Documented the project history and the live 1.7.0 CLI results. The optional permission described in the README is a user setting. This documentation adds no permissions.

## 1.7.0

- **Menu change.** Choice 1 continues the current request and postpones the offered list. Choice 2 explores BBQ. Choice 3 opens the dashboard. Check the displayed wording when returning to an older chat.
- Added a way to save an interrupted project separately from the previous offer. Added capture notes and source-session lookup. Automatic previews omit the notes.
- Changed assistant guidance so discussing a topic leaves it pending. A changed entry cancels a stale attempt to resume and snooze the list together.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/f6b2307a48667ddbed7e50a025aa1a1e31b8662a) · [Live CLI comparison](docs/FIELD-TESTS.md#lantern-loop)

## 1.6.0

- Added Master queue and By project views, expandable groups, project ordering and sidebar drops. The footer closes the dashboard. The selected row has its own completion control.
- Removed the dashboard snooze button. Topics with deadlines show time remaining. Conversational postponement still works.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/2fd874425a35f0e8f5c3615db048b5b028b87306)

## 1.5.2

- Added persistent drag and keyboard ordering to the queue and alerts. Arranging the dashboard leaves chat notification timing alone.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/42d8c8220d71f5f16539af123e077f2840689245)

## 1.5.1

- Added an opt-in Analyze Chats guide and dashboard review alerts. Users can add or ignore suggestions and the originating session can read the decision.

[Guide](https://github.com/DirkTheMerc/mcp-bbq/commit/c1ac77b17557a56ad446ca76d38d818d5e386eca) · [Alerts](https://github.com/DirkTheMerc/mcp-bbq/commit/950f55e91e879d2d5891c49a49eba626c004eb13)

## 1.5.0

- Added project assignment, a local Windows dashboard, project counts and references for bringing one selected topic into chat. Existing entries start uncategorized.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/fa47b7087d7e7a1872949d2ad3d89dd3ea8409dc)

## 1.4.2

- Grouped eligible topics into one offer. Show three, seven more, then ten at a time. A group snooze covers the original set, including unseen pages. Saving a topic can preserve the current session's idle clock.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/9eeb80f3cb021a320956abd040282ed92eab47f2)

## 1.4.1

- Moved the reminder choice ahead of long answers and asked the assistant to wait. Added cross-chat quiet time until local midnight or a specified time.

[Opening](https://github.com/DirkTheMerc/mcp-bbq/commit/4a702b3c067f14ac8f77153e7efe9842c9509c6c) · [Pause](https://github.com/DirkTheMerc/mcp-bbq/commit/39022ece98e08ba6e28794a84fe921c5e73c92b2)

## 1.4.0

- Moved from a JSON inbox to SQLite with searchable history, conversational updates, idle returns, session mute, timed topics and an optional Windows tray alarm. The original JSON remains a snapshot after import.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/fc717d14cdd1040d5619073cd4b806d85e01b6bd)

## 1.3.0

- First public source snapshot under the BBQ name. Paired session startup with the first submitted prompt, keeping saved prose in MCP results. The plugin retained its original installation identifier.

[Source](https://github.com/DirkTheMerc/mcp-bbq/commit/4eb7bf7044cc36589f5fa990d15da9724031c98f)

## Earlier local builds

- **1.1.0** improved capture fidelity and case handling, moved acknowledgment to the local inbox and removed the MCP dismissal tool of that era. Later versions introduced reversible history and conversational updates.
- **1.0.0** introduced the persistent local inbox as Next Time We Talk. [Early experiments](docs/FIELD-TESTS.md#early-experiments) explain why a successful read was only part of the problem.
