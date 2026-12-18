# Subagent Brief: OasisBot Manager, UI, and Bridge

> Give this file to the agent you want to work with. I want actual project work, not just design suggestions or a mockup. We will discuss the visual design together. This brief describes the current implementation as of its writing; inspect the repository before making assumptions because the code may have changed.

## Repository and required branch

- Repository: https://github.com/ro1nxedit-creator/bot-app
- Working branch containing this project: `arena/2b74b6d7-bot-app`
- Open the branch directly: https://github.com/ro1nxedit-creator/bot-app/tree/arena/2b74b6d7-bot-app
- Manager directory: https://github.com/ro1nxedit-creator/bot-app/tree/arena/2b74b6d7-bot-app/Manager
- Bridge directory: https://github.com/ro1nxedit-creator/bot-app/tree/arena/2b74b6d7-bot-app/OasisBot/Library/RSBot.Core/Bridge

**Important:** Do not assume the default branch `main` contains the project directories. Before reporting missing files, verify that you are inspecting the working branch above. To clone a fresh copy of that branch:

```bash
git clone --branch arena/2b74b6d7-bot-app --single-branch https://github.com/ro1nxedit-creator/bot-app.git
```

If the repository is private, use the GitHub access already available in your environment; do not ask me to share passwords or access tokens in chat.

---

You are an experienced C# / WPF developer and UI designer. Help me build a personal **OasisBot Manager** for managing Silkroad accounts. I am not a programmer; I build the project using GitHub Actions. Explain things simply and take care of the technical implementation yourself.

## 1. End goal

I want a single Manager window with an independent tab per account/profile. From the custom interface I ultimately want to perform **everything available in the original OasisBot UI**. Put the custom pages in a **left sidebar**:

- Dashboard
- General
- Training
- Skills
- Protection
- Party
- Inventory
- Items
- Map
- Statistics
- Chat
- Log
- PyPlugins
- Original bot: switch to the embedded original bot interface, so I can use features that have not been migrated or fall back when something goes wrong.

Each custom page must actually work and target the account in the selected tab. **A page is not complete just because its buttons are visible.** Clearly identify unimplemented functionality and leave it accessible through Original bot instead of presenting misleading controls.

This is a personal project. You may modify OasisBot source code if it makes implementation easier, but preserve user files and settings. Compatibility with future upstream updates is not a priority.

## 2. Current implementation — inspect and verify it yourself

- `Manager/`: WPF application targeting `.NET 8 Windows`, using `WPF-UI` with a dark theme. The main window is a `FluentWindow` with an integrated title bar. Work on this stack; do not switch to Electron or a web interface without discussing it with me.
- `Manager/MainWindow.xaml` and `.xaml.cs`: sidebar, account tabs, process launching and embedding the original bot window. Embedding includes DPI and cross-process input-focus handling. The user previously tested tab switching, typing and dropdowns successfully on Windows; **do not break this behavior**.
- `Manager/Views/AccountDashboard.*`: initial dashboard, account status and Start/Stop.
- `Manager/Views/GeneralPage.*`: initial, incomplete General page. Its current layout needs better organization. Compare it against the original page; do not assume it is complete.
- `Manager/Services/BridgeClient.cs` and `ProfileService.cs`: local communication and bot/profile discovery.
- `OasisBot/Library/RSBot.Core/Bridge/`: the current bridge is integrated into the bot, not a separate plugin DLL. Start with `BridgeServer.cs`, `BridgeProtocol.cs`, and `GeneralBridge.cs`. Each bot process listens on a separate TCP port bound to `127.0.0.1` and writes discovery information under `User/<Profile>/`. The current protocol uses one JSON line per request/response.
- `OasisBot/Plugins/RSBot.General/Views/Main.cs`: the original General page and bridge integration for some of its settings. Other pages are in `OasisBot/Plugins/`, and botbases are in `OasisBot/Botbases/`.
- `PROJECT-PLAN.md` and `README.md`: project plan and build information. Update them when implementation status changes.
- `.github/workflows/build-windows.yml`: builds the bot and Manager and currently produces a small `OasisBot-General-Update` as well as a full package. `.github/workflows/build-manager.yml`: Manager-only build.

**Bridge clarification:** the current design uses one bridge per bot process, not a separate server per page. You may organize its contracts and handlers by feature or page, but preserve process/profile isolation, independent ports and correct routing from the Manager. Discuss a substantial architectural change before making it.

## 3. Design and user experience

- Create a modern, cohesive UI using WPF UI, with a title bar integrated into the application colors, a clear left sidebar, comfortable spacing and good readability.
- Start by redesigning **General** based on our discussion: group settings meaningfully, make fields, dropdowns and buttons clear, and provide loading, disconnected, error and saved states. Do not merely make a long list of checkboxes.
- Clearly identify the selected profile; preserve account tabs and easy switching between accounts and between the custom interface and Original bot.
- Establish a reusable visual language and components for the remaining pages. Account for smaller windows, DPI/scaling, resizing, scrolling, keyboard input, dropdowns and modal dialogs.
- I want to discuss the design with you. Show a concept or images/mockups when your environment permits and ask me about important visual decisions. If you cannot run or preview a Windows interface, say so explicitly; do not claim to have seen it.

## 4. Functional integration and bridge

1. Inspect every control, handler and dependency in the original General page. Make a concise comparison table: original function, location in the new design, whether it is actually implemented, and how it will be tested. Keep the table updated.
2. Migrate settings and actions progressively, preserving validation, persistence and original UI behavior. Inspect the actual source for client start/close and clientless, account and character selection/management, game path and client type, login/captcha/delays, queue and sound settings, and everything else actually present. Do not invent names or behavior.
3. Avoid duplicating bot logic or writing configuration directly in a way that leaves the original page stale. Use suitable interfaces/services, and safely marshal WinForms interactions to the UI thread. An asynchronous action or confirmation dialog is not necessarily successful just because the request was sent.
4. Maintain process and profile isolation and verify process/profile identity when routing commands. Handle stale port files, lost connections, process exit, tab changes while awaiting responses, reconnection, overlapping saves, and stale updates overwriting newer edits.
5. Do not put passwords, login data or captcha values in logs, temporary files or GitHub artifacts. Do not transmit passwords without necessity. The current bridge is local-only but **unauthenticated**; PID/profile checks are not authentication. Before adding sensitive commands or credential management, design appropriate local protection and discuss compatibility implications. Do not expose the bridge on the LAN.
6. Actions that can close a game client or materially change state need clear status and appropriate confirmation. If the bot rejects or does not perform an action, report the actual error; never claim fake success.
7. Organize feature handlers and data contracts for maintainability and testing. Document what is actually implemented and Manager/bridge version compatibility.

## 5. Builds and update size

- GitHub Actions is the primary build mechanism. Preserve a separate Manager-only build for UI-only changes and a small update package containing **all changed files and required dependencies** when the bot or bridge changes. Never include `User` data in artifacts.
- Do not call a package “Manager only” if the new version requires updated bot DLLs. Document the compatible base version, installation and backup steps. Changed-file updates are currently manual; the **automatic updater is not complete**.
- Verify the actual Actions results, package contents and size. A successful build does not prove the UI or game were runtime-tested.

## 6. Testing and acceptance

Add automated tests where feasible: input validation, bridge protocol, profile isolation, connection failure and version compatibility. Provide clear Windows manual test steps covering:

- Two accounts; switching accounts/pages and Original bot; keyboard, text fields and dropdowns.
- Changing every General setting, confirming it in the original bot, restarting to verify persistence, and ensuring the other profile is unaffected.
- Client start/close actions, modal dialogs, rejection and disconnection cases, tested safely.
- Embedded bot display, DPI and input focus while navigating, and closing the Manager without losing data.

If you do not have a Windows machine/game or cannot run a test, say exactly what remains untested and ask me for a specific test. Do not claim all of General is complete until every original feature has been compared and tested.

## 7. Delegation and deliverables

You may use subagents in **isolated working copies**: one for UI design, one for a General feature inventory, one for bridge/tests. Define file ownership and shared contracts, then integrate and review the work yourself to avoid overwriting changes. Do not upload user data or secrets or alter user account files.

At the end, provide:

1. Code, a patch or a clear link to the changes so I can give them to the primary agent for review and integration; identify changed files and new dependencies.
2. A design description and screenshots if possible; distinguish working functionality from anything not implemented.
3. Actual build and test results and the specific parts needing my Windows testing.
4. The correct update package, its size and safe installation steps that preserve `User`.
5. Any protocol changes or compatibility constraints the primary agent needs to know.

Start by reviewing the project and inventorying General, then propose an organized design for discussion. After I approve it, implement and connect it progressively.
