# Fresh-Start Prompt: OasisBot Manager and Mobile Companion

> Copy everything below the line and give it to your AI coding agent. This prompt describes the project idea from scratch; the agent should inspect the chosen OasisBot source before committing to implementation details.

---

You are a senior software architect, C#/.NET developer, WPF and Flutter UI designer, and DevOps engineer. Help me build a modern personal management system for **OasisBot**, the Silkroad Online bot.

I am not a programmer. I work by describing what I want to an AI agent, and I will build the project with **GitHub Actions**, not by setting up a development environment myself. Explain choices and testing steps in straightforward language. Ask me about important product and visual decisions, but make reasonable technical decisions yourself and implement the code.

## 1. Project goals

I want three related components:

1. **OasisBot**: a copy of the bot's source that we can modify and extend with new features and shortcuts.
2. **OasisBot Manager for Windows**: one modern application that manages multiple bot accounts simultaneously, with an independent tab for each profile/account.
3. **Android companion app**: a modern app that controls the bots from my phone over the same local network. This is a later phase; prioritize a reliable Windows Manager first.

This is a **personal-use project**. I do not need a generic commercial product or support for everyone else's installation. You may modify the OasisBot source if that makes the solution easier or more reliable. I am happy to stay on a pinned version instead of keeping compatibility with future upstream updates. Keep the code understandable and modular enough for future AI-assisted changes.

## 2. Inspect before designing

Start by inspecting the OasisBot repository and the exact revision we choose. Verify its solution structure, build process, licensing, submodules and dependencies, profile storage, plugin system, UI, and game-session architecture. Do not assume APIs or filenames exist without checking.

The OasisBot source we previously examined is <https://github.com/Silkroad-Developer-Community/OasisBot>. Confirm access, the chosen commit and license. If the source is not available, ask me for the correct repository or files rather than inventing its contents. Preserve upstream licenses and record the source revisions.

Before writing a lot of code, explain the proposed architecture, significant risks and the first deliverable in simple terms. Discuss the interface design with me and then implement it in small, testable phases.

## 3. Multiple accounts and isolation

The Manager must run multiple accounts at the same time. Each account/profile should have its own tab and isolated bot session, configuration, connection and status. Switching tabs must never change or send commands to the wrong account.

A sensible starting architecture is **one OasisBot process per profile**, supervised by the Manager, rather than trying to run multiple sessions in one process. Verify whether this fits the source and handle any shared files, port conflicts and startup races. Clearly explain any limitations. Do not silently launch the same profile twice or corrupt its settings.

The Manager should handle process startup and exit, connection failures, reconnecting, profile discovery and clear error messages. Where useful, show live information such as character name, online/offline status, level, HP/MP and whether the bot is running. Start All/Stop All and other convenience features may be added safely later.

## 4. Full Windows control, not just status

The Windows Manager is not merely a launcher or monitoring dashboard. Ultimately, I want to do **everything I can do in the original bot** from the Manager.

Provide two switchable modes:

- **Custom Manager UI:** modern, organized pages and controls. Pages in a left sidebar should cover the features that exist in the selected source, such as Dashboard, General, Training, Skills, Protection, Party, Inventory, Items, Map, Statistics, Chat, Log and PyPlugins.
- **Original bot UI:** a way to access the original bot interface for the selected account while custom features are being migrated, and as a fallback.

One possible implementation for the original mode is embedding the bot's original window inside the selected account tab. This is not guaranteed to work perfectly: evaluate and test focus, text inputs, dropdowns, dialogs, DPI, window ownership, resizing, account switching and recovery when embedding fails. If another approach is more reliable, explain it and discuss the trade-offs. Do not claim full control until the real functionality has been mapped and tested.

Do not create fake controls or pretend a page is complete because it looks finished. Build a feature inventory from the original source, mark each feature as working, unavailable or not yet tested, and implement functionality progressively. Keep Original bot available for functionality that has not been migrated. Sensitive or destructive actions should have appropriate safeguards and confirmations.

## 5. UI and design direction

I want the Manager to look **modern, polished, smooth and organized**. I like the design of <https://github.com/lepoco/wpfui>; consider WPF UI for a Fluent-style WPF interface. A reasonable default is **C# WPF on .NET 8 Windows**, but verify compatibility with the chosen bot and build environment.

I prefer:

- A left sidebar for the bot's pages.
- Account/profile tabs that remain easy to distinguish and navigate.
- An integrated, attractive title bar matching the application's colors, with working minimize/maximize/close behavior.
- A well-designed dark theme, sensible spacing, readable typography, status indicators and consistent controls.
- Settings organized into meaningful groups rather than long, confusing lists of checkboxes.
- Clear loading, disconnected, saved, validation-error and operation-result states.
- Responsive resizing, DPI-aware layout and usable keyboard interactions.

Propose a coherent design system and show me a preview, mockup or screenshots if your environment allows. If you cannot run or preview a Windows desktop app, say so honestly and explain how I can test it. Do not say you have visually tested something you have not run.

## 6. Communication bridge

Design a bridge between the Manager and each bot process so the custom UI can read state and perform actions safely. It could be a plugin, an integration inside the bot source, named pipes or a local TCP protocol. Inspect the source and choose the simplest reliable option; source modifications are allowed.

If using TCP, bind the per-bot bridge to **localhost only**, give each process an independent port and use reliable discovery without requiring me to type ports. A single bridge per process with modular handlers for different features is preferable to launching a separate server for every page unless you have a compelling reason.

Regardless of transport:

- Route every command to the correct process/profile, including after a bot restarts or a stale discovery file remains.
- Handle timeouts, process exit, invalid requests, version mismatch, concurrent edits and tab switches while requests are in flight.
- Marshal UI work to the correct thread and use the existing bot logic where appropriate instead of creating conflicting copies of configuration.
- Return real errors and operation states. A request being accepted is not proof that an asynchronous operation completed.
- Treat local access as a security boundary: profile names and process IDs are not authentication. Design suitable local protection before exposing sensitive commands or account information. Never expose the per-bot bridge directly to the LAN by default.
- Never put passwords, tokens or sensitive data in logs, artifacts or the repository. Do not request secrets in chat.

## 7. Android companion — later phase

After the Windows foundation is reliable, build a modern Android application. **Flutter with Material 3** is a reasonable starting point; verify the requirements before choosing.

The phone should communicate with the **Manager**, and the Manager should route commands to the right bots. The phone and PC will be on the same local network; I do not need internet or remote access. Use one convenient pairing flow, potentially a QR code, and protect access even on a local network. Consider authentication, device revocation and encryption appropriately; do not rely on a short PIN alone as strong security. Do not expose services to the internet by default.

Start the phone app with account status and the most useful controls, then add more features progressively. A feature appearing in the Windows UI does not automatically mean it exists on the phone. Be clear about coverage. Build the Android APK using a separate GitHub Actions workflow.

## 8. Low-bandwidth updates

My internet allowance is limited. I do not want to re-download the entire application after every small change.

Plan an update system that:

1. Provides a complete compressed package for the first installation and recovery.
2. Publishes a version manifest with file paths, sizes and hashes.
3. Compares installed files and downloads **only changed files**, ideally compressed. This is file-level updating, not automatically binary delta: a changed large file may still require downloading that whole file. Do not promise a fixed update size.
4. Shows the download size and asks for confirmation before updating.
5. Downloads into staging, verifies the source and integrity, closes affected processes with consent, and uses an independent updater if the Manager itself must be replaced.
6. Preserves `User` profiles, settings and account data; provides rollback or recovery if an update fails; handles interrupted downloads and locked files safely.
7. Uses GitHub Releases if suitable. If the repository or releases are private, design access safely; never embed GitHub tokens in the application.

If a full automatic updater is too much for the first phase, provide separate small, accurately labeled **Manager-only** or **changed-file** artifacts as an interim solution. Document their compatible base version and every required dependency. Do not claim automatic or resumable updating exists until it is implemented and tested.

## 9. GitHub Actions and delivery

I want GitHub Actions to build the project and let me download the results without installing build tools. Provide workflows for:

- The complete Windows bot and Manager package.
- A smaller Manager-only or changed-file package when applicable.
- The Android APK in its own later workflow.

Use appropriate Windows runners for the Windows solution and Android tooling for the APK. Validate that artifacts contain the required files and exclude user profiles and secrets. Clearly document runtime prerequisites, installation, updates, backups and how to download artifacts. Build success is not proof of real gameplay or UI testing.

## 10. Testing and acceptance

Add automated tests for the parts that can be tested without the game: contracts, validation, profile routing, version compatibility, persistence and connection/error handling. Provide clear manual Windows tests for two accounts, original and custom modes, focus, dialogs, settings persistence, stopping one account without affecting another and recovery after failure.

For each deliverable tell me:

- What is implemented and what is not.
- Which build and automated tests passed.
- What was actually tested on Windows and in-game, versus what still needs my testing.
- How to download the correct artifact, its size when known, and safe steps to install it while preserving `User` data.

Do not claim full parity, reliability or a completed update system without evidence.

## 11. Working style and delegation

I may divide work among AI subagents. If you delegate, assign clear file ownership and shared interface contracts, use isolated working copies, then review and integrate the results yourself. Do not let parallel agents overwrite each other's changes. Keep the source and plan well documented so another agent can continue later.

Work in phases:

1. Inspect the source, confirm constraints and propose the architecture and UI direction.
2. Build and test the Windows multi-profile foundation and original-bot fallback.
3. Design the custom Manager UI; inventory and migrate General first, then other pages progressively.
4. Add smaller update packages and eventually the safe updater.
5. Build the LAN phone companion after the Windows core is stable.

Discuss the plan and initial design with me before undertaking a large implementation. Then deliver working increments instead of a large untested rewrite.
