# Decisions behind BBQ

[Home](../README.md) · [Journey](JOURNEY.md) · [Field tests](FIELD-TESTS.md) · [Changelog](../CHANGELOG.md)

These architectural decision records (ADRs) reconstruct the choices behind the Windows preview through 1.7.0. The numbers give each decision a stable link. A later change can supersede a decision while preserving the reason it once made sense.

## ADR-001

### Let the host signal the opening

**Adopted by 1.3.0.** We wanted an ordinary first prompt to surface a reminder. Starting MCP early made the queue available, but we found no reliable way to give that server first access to every submitted prompt.

Use `SessionStart` to mark the conversation and `UserPromptSubmit` to evaluate the opening. Keep the user prompt intact. Store the session transition and offer in the same transaction so racing submissions can't both claim a fresh opening.

**Cost.** Both hooks need trust. The submit hook receives subsequent prompts too. A delegated task can start without an ordinary prompt, and the model can skip a read or omit a mention. [Hook logic](../src/Hooks.cs)

## ADR-002

### Separate a reminder from permission to act

**Adopted in early builds, refined in 1.7.0.** Text matching could mistake hidden markup for delivery. Putting arbitrary saved text into hook instructions also gave old prose authority it didn't need.

Keep saved prose in MCP results and treat it as data. An offer records an opportunity. A read lets the assistant discuss a topic. Neither event completes the item. The user can inspect the original even if a preview drops a detail.

**Cost.** The model must retrieve the content. A revision check protects against concurrent edits, while the host and model still have to interpret user intent correctly. The server cannot certify what appeared on screen. [Early evidence](FIELD-TESTS.md#early-experiments) · [Display handling](../src/Mcp.cs)

## ADR-003

### Keep history through upgrades and reversals

**Adopted in 1.4.0.** People wanted to recall ideas they had used days earlier. Deletion made that impossible, and restoring an old inbox during rollback could erase newer work.

Keep pending, used and dismissed entries in SQLite with activity history. Import the legacy JSON once. Roll back package files separately from the current data.

**Cost.** Dismissed material remains on disk. Old JSON readers cannot see subsequent SQLite changes. Keep working backups private and avoid mixed writers. [Storage](../src/Store.cs) · [Rollback limits](../README.md#data-and-upgrades)

## ADR-004

### Give a list one decision

**Adopted in 1.4.2.** With individual timers, saving a tenth idea could interrupt the first nine or shift when the user expected to hear about them. With a single unbounded reply, a large queue could bury the conversation.

Take a snapshot of eligible IDs and revisions. Preview three, then seven, then ten per request. Snoozing affects the whole snapshot. A later addition stays outside it. A conversational save can preserve the previous activity time with the current capture token.

**Cost.** If a member changes, the choice can fail and require review. That protects the user from rescheduling a list different from the one they saw. [Queue transactions](../src/Queue.cs) · [Clock and paging checks](../tests/Checks.cs)

## ADR-005

### Browse locally and act on a specific item

**Adopted in 1.5.0–1.6.0.** A flat queue hid relationships. Reading every entry into chat consumed context. A window-level **Done** action could finish a topic when someone meant to close the window.

Let the dashboard browse and organize projects locally. Copy a single reference into chat when needed. Keep review suggestions separate until a person chooses **Add**. Put completion on the selected row and reserve the footer for closing.

**Cost.** The window belongs to the machine running BBQ. A remote client can't show it on another computer. Reordering the dashboard doesn't change the order of automatic offers. [Dashboard](../src/Dashboard.cs) · [Project views](../src/Views.cs)

## ADR-006

### Preserve the work that a reminder interrupts

**Adopted in 1.7.0.** The [bottled-water conversation](FIELD-TESTS.md#bottled-water) showed two failure modes. A new project could disappear from view during a detour. An older one-line topic could require a long history search to recover its purpose.

Ask the current assistant to extract a project, topic and useful context before reading the older offer. It already has the conversation, so a separate agent usually adds a handoff for a small save. Keep notes out of the initial preview. Fetch them when a person chooses an item. Keep authorized searches available.

Put the original request first. Choosing it resumes the work and moves its unchanged parked entry to used history. Exploring BBQ or opening the dashboard leaves that entry pending. Clarifying a saved topic leaves it pending too.

**Cost.** The model can misunderstand what deserves saving. A summary can omit details. A successful park can leave an entry behind if the user walks away. [Capture instructions](../plugin/skills/next-time-we-talk/SKILL.md) · [Why ordinary saves stay in chat](../README.md#why-bbq-saves-ideas-without-spawning-agents)

## ADR-007

### Make unattended capture an individual permission

**Verified configuration option for 1.7.0.** In [Lantern Loop](FIELD-TESTS.md#lantern-loop), the hook ran and retrieval succeeded, but a noninteractive client couldn't approve a write. Approving every BBQ tool would also grant capabilities unrelated to this failure.

Document an opt-in approval for `park_request` only. The server checks the current offer, limits parking to one successful entry during the opening, and rejects exact duplicates in the same project. A later prompt closes that write window.

**Cost.** A model-selected summary can enter the shared local queue without a per-save question. These checks can't establish whether a summary is appropriate. The user controls this setting. Other operations, including `continue_request`, retain their own approval requirements. [Configuration and removal](../README.md#optional-unattended-capture)

## Recording the next decision

Give the decision a stable number, version and status. Describe the incident, the alternative considered, the choice, its cost and the evidence. If the choice changes, link the old and new records in both directions. Keep proposals distinct from implemented behavior.
