# OasisBot Manager

خطة المشروع الكاملة وحالة التنفيذ: [PROJECT-PLAN.md](PROJECT-PLAN.md).

This repository contains a pinned copy of OasisBot and SDUI, an experimental WPF manager and a local-only bridge. OasisBot is licensed under its included `OasisBot/LICENSE`; SDUI has its own license in `OasisBot/SDUI/LICENSE`.

## Build

Push the branch to GitHub and run **Build Windows** under Actions. Download and extract the `OasisBot-Windows` artifact. Run `OasisBot-Manager.exe` from the extracted directory; the Windows .NET 8 Desktop Runtime (x86 for OasisBot and x64 for the manager) must be installed. Use an existing profile or type a new one and open it. Configure the game in the original bot interface. The manager attempts to host that interface inside each profile tab.

The manager polls the selected account status after checking the bridge process ID, profile and protocol version. This is not authentication; other local applications may connect to the bridge. The bridge listens only on loopback on an OS-selected port; discovery files are in `User/<profile>/`. Do not expose it to the network. This first version is experimental: embedding cross-process windows can fail or affect dialogs, focus and scaling. It has not been validated with a real game. Mobile control, LAN access, updates and native manager controls are not implemented yet.

Upstream OasisBot revision: `84fc7e6d4bdf511b911ee4106aa0d27577ca85a6`; SDUI revision: `a965d1943ba19e66171d82bab507f788f8d13f72`.

## Manager appearance

The Manager uses a shared dark theme and redesigned navigation and feature pages. This is a visual update and retains bridge protocol v12; Windows visual, scaling and interaction testing is still required.

## Manager-only updates

The **Build Manager Only** GitHub Actions workflow publishes `OasisBot-Manager-Only`. With the manager and bots closed, back up your installation first, then extract **all** files in that artifact into the existing OasisBot folder and allow replacement. Do not delete or replace `User/`. This is a manager-only package, not an automatic updater. The current Manager requires **bridge protocol v12**, so the installed OasisBot build must already include the matching `RSBot.Core.dll`, `RSBot.General.dll`, `Data/Plugins/RSBot.Skills.dll`, `Data/Plugins/RSBot.Protection.dll`, `Data/Plugins/RSBot.Party.dll`, `Data/Plugins/RSBot.Inventory.dll`, `Data/Plugins/RSBot.Items.dll`, `Data/Plugins/RSBot.Map.dll`, `Data/Plugins/RSBot.Statistics.dll`, `Data/Plugins/RSBot.Chat.dll`, `Data/Plugins/RSBot.Log.dll` and `Data/Bots/RSBot.Training.dll`. Updating from the previous bridge version requires the full `OasisBot-Windows` build or the matching `OasisBot-Log-Update`; the Manager Only artifact cannot upgrade an older bot bridge.

The new dashboard offers character status and basic Start/Stop for the selected profile. The **Original bot** view retains the full original interface; other custom controls have not yet been implemented. Window embedding and dashboard actions still need testing on Windows with live accounts.

## General settings (bridge protocol v12)

The custom General page is organized into client/session, automated login, bot startup, and queue/alerts cards. It includes the executable path, client version, start/kill client, clientless start/disconnect, go-clientless, client visibility, startup/connection options, character auto-selection strategy, delays, queue threshold and pending-window toggle. Changes are sent to the matching running profile and applied through the original General view's handlers on its UI thread. Destructive client actions require confirmation in the Manager. Client actions report "request sent" and then rely on refreshed state; they do not claim completion before the state changes.

Saved-account management, passwords, secondary passwords, static captcha text and the sound notification editor intentionally remain in **Original bot**. They are linked from the custom page and are not transmitted through the bridge. This requires the matching bot bridge and General plugin, not just an older Manager Only build. From the full build, `OasisBot-General-Update` contains the manager plus the updated `RSBot.Core.dll`, `Data/Plugins/RSBot.General.dll`, `Data/Plugins/RSBot.Skills.dll`, `Data/Plugins/RSBot.Protection.dll`, `Data/Plugins/RSBot.Party.dll`, and `Data/Bots/RSBot.Training.dll` for the compatible previous installation. Close all bots and manager and back up the installation and `User` before extracting into the existing folder.

## Training settings (bridge protocol v12)

The custom Training page covers the original page end to end: training coordinates and radius, current-position capture, walk-around/return-to-center behavior, saved-area selection/add/removal, walkback browse/apply/clear/record, NavLink update, mount/speed-drug/reverse-scroll/buff options, all Berserk switches and the 2–10 monster threshold, advanced targeting options, and the ten original monster-rarity behavior rows (Avoid, Prefer, Berserk or none). Changes use the original `PlayerConfig.Profile.Training` and `PlayerConfig.Profile.Avoidance` objects and are saved per character inside the selected profile. The bridge rejects writes until that character's config is loaded.

The Training bridge is registered by `RSBot.Training`, so a Manager-only package is not enough. Use `OasisBot-Windows` or `OasisBot-Training-Update`, which includes the updated `RSBot.Core.dll`, `Data/Bots/RSBot.Training.dll`, `Data/Plugins/RSBot.General.dll`, `Data/Plugins/RSBot.Skills.dll`, `Data/Plugins/RSBot.Protection.dll`, and `Data/Plugins/RSBot.Party.dll`. Close the bot and Manager, back up the installation and `User/`, then extract without deleting user data. Recording opens the original script recorder; NavLink downloads only the public navigation dataset. Windows runtime behavior still requires manual validation with two profiles and a live client.

## Tests

`tests/OasisBot.Manager.Tests` covers General and Training numeric/path/area validation, bridge discovery identity checks, the v3 contract shape, and the original Training rarity catalog. Both Windows workflows run the tests before publishing artifacts. These tests do not replace Windows manual testing with two profiles and a live client.

Training changes require an active, matching character configuration. Coordinates displayed by the Manager are world coordinates, not internal sector offsets. Review the original Training window and test carefully before unattended use. Monster rarity IDs are matched exactly except for the original combined Unique/Unique II row.

## Skills settings (bridge protocol v12)

The custom Skills page offers attack and buff lists, choices, mastery, resurrection and active buffs. Use `OasisBot-Skills-Update` or the full `OasisBot-Windows` artifact; Manager-only updates do not update the bot bridge. Each small update includes the current Core, General, Skills, Protection, Party, Inventory, Items and Training DLLs. Close the Manager and bots, back up the installation and `User/`, and extract without deleting user data. Icons, real skill casts, persistence and two-profile behavior still require Windows gameplay testing.

## Protection settings (bridge protocol v12)

The Protection page controls recovery, pets, return-to-town triggers and stat distribution. Use `OasisBot-Protection-Update` or the full build, not Manager-only, to upgrade the bridge. Back up the installation and `User/` before extracting with all bot processes closed; do not delete user data. Recovery, stat allocation and multi-profile behavior still require Windows gameplay testing.

## Party settings (bridge protocol v12)

The Party page controls auto-party, party matching and buff assignments. Use `OasisBot-Party-Update` or the full build to upgrade the bot bridge; Manager-only is not sufficient. All small update bundles include the current Core, General, Training, Skills, Protection, Party, Inventory and Items DLLs. Close all bots and the Manager and back up the installation and `User/` before extraction. Invitations, matching, buffs and multiple profiles still require live Windows testing.

## Inventory (bridge protocol v12)

The Inventory page provides live containers, automatic-use settings, and item actions. Use `OasisBot-Inventory-Update` or the full build; Manager-only cannot upgrade the bot bridge. Close all processes and back up the installation and `User/` before extracting. Item commands check selected item details to reduce stale-slot mistakes, but identical items cannot always be distinguished. Item drops, moves, sorting, scrolls and multi-profile behavior require careful live Windows testing.

## Items (bridge protocol v12)

The Items page configures shopping lists, sell/store filters and pickup behavior using the original character settings. Use `OasisBot-Items-Update` or the full Windows build; Manager-only cannot update the bridge. Close all processes and back up the installation and `User/` before extracting. Shopping, filter persistence, character isolation and in-game behavior require careful live Windows testing.

## Map (bridge protocol v12)

The Map page shows a minimap and entities, and offers confirmed map movement. Movement uses the selected frame and is rejected if the character moves or the frame expires; refresh and retry in that case. All small update bundles include the current Core and modified plugin DLLs. Use `OasisBot-Map-Update` or the full Windows build, close all processes and back up the installation and `User/` before extracting. Map rendering, movement, dungeons and multiple profiles need live Windows testing.

## Statistics (bridge protocol v12)

The Statistics page displays original runtime calculators and per-character visibility settings. Resetting statistics clears runtime totals; they are not saved across sessions. Use `OasisBot-Statistics-Update` or the full Windows build to update the bridge. Close all processes and back up the installation and `User/` before extracting. Counters, rates, resets and multi-character isolation require live Windows testing.

## Chat (bridge protocol v12)

Chat exposes the original channels and sends through the bot. History is temporary, kept separately per bot process and cleared on disconnect; entries shown in the Manager are truncated to 512 characters to limit memory use. Messages sent from the Manager are limited to 4,000 characters. A sent request is not proof of delivery; if a reply times out, check the conversation before retrying. Use `OasisBot-Chat-Update` or the full Windows build, close all processes and back up the installation and `User/` before extracting. Live chat, private recipients, global items and two-profile isolation require Windows gameplay testing.

## Log (bridge protocol v12)

The Log page displays recent runtime diagnostics, including environment messages before a character connects. Enabled changes the original per-profile logging setting; level filters and Manager history are temporary. The Manager retains up to 1,000 entries, shows up to 300, and truncates individual entries to 2,048 characters; it can retain diagnostics while original logging is disabled. Clear removes the in-memory/original view history, not existing daily files. Use `OasisBot-Log-Update` or the full Windows build, close all processes, and back up the installation and `User/` before extracting. Live log filtering, disk logging and multi-profile isolation require Windows testing.
