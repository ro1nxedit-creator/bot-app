# OasisBot Manager

خطة المشروع الكاملة وحالة التنفيذ: [PROJECT-PLAN.md](PROJECT-PLAN.md).

This repository contains a pinned copy of OasisBot and SDUI, an experimental WPF manager and a local-only bridge. OasisBot is licensed under its included `OasisBot/LICENSE`; SDUI has its own license in `OasisBot/SDUI/LICENSE`.

## Build

Push the branch to GitHub and run **Build Windows** under Actions. Download and extract the `OasisBot-Windows` artifact. Run `OasisBot-Manager.exe` from the extracted directory; the Windows .NET 8 Desktop Runtime (x86 for OasisBot and x64 for the manager) must be installed. Use an existing profile or type a new one and open it. Configure the game in the original bot interface. The manager attempts to host that interface inside each profile tab.

The manager polls the selected account status after checking the bridge process ID and profile. This is not authentication; other local applications may connect to the bridge. The bridge listens only on loopback on an OS-selected port; discovery files are in `User/<profile>/`. Do not expose it to the network. This first version is experimental: embedding cross-process windows can fail or affect dialogs, focus and scaling. It has not been validated with a real game. Mobile control, LAN access, updates and native manager controls are not implemented yet.

Upstream OasisBot revision: `84fc7e6d4bdf511b911ee4106aa0d27577ca85a6`; SDUI revision: `a965d1943ba19e66171d82bab507f788f8d13f72`.

## Manager-only updates

The **Build Manager Only** GitHub Actions workflow publishes `OasisBot-Manager-Only`. With the manager and bots closed, back up your installation first, then extract **all** files in that artifact into the existing OasisBot folder and allow replacement. Do not delete or replace `User/`. This is a manager-only package, not an automatic updater; it requires a previously installed compatible build of OasisBot with the bridge and the x64 .NET 8 Desktop Runtime. If OasisBot/bridge code changes, use a compatible full Windows build instead.

The new dashboard offers character status and basic Start/Stop for the selected profile. The **Original bot** view retains the full original interface; other custom controls have not yet been implemented. Window embedding and dashboard actions still need testing on Windows with live accounts.

## General settings (initial subset)

The custom General page includes startup, connection, character selection, queue options and delay/threshold values. Changes are sent to the matching running profile and applied through the original General view's handlers. Client launch, accounts, captcha, delays and other General controls remain in Original bot. This requires the matching bot bridge and General plugin, not just the Manager Only build. From the full build, `OasisBot-General-Update` contains the manager plus the updated `RSBot.Core.dll` and `Data/Plugins/RSBot.General.dll` for the compatible previous installation. Close all bots and manager and back up the installation and `User` before extracting into the existing folder.
