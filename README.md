# OasisBot Manager

خطة المشروع الكاملة وحالة التنفيذ: [PROJECT-PLAN.md](PROJECT-PLAN.md).

This repository contains a pinned copy of OasisBot and SDUI, an experimental WPF manager and a local-only bridge. OasisBot is licensed under its included `OasisBot/LICENSE`; SDUI has its own license in `OasisBot/SDUI/LICENSE`.

## Build

Push the branch to GitHub and run **Build Windows** under Actions. Download and extract the `OasisBot-Windows` artifact. Run `OasisBot-Manager.exe` from the extracted directory; the Windows .NET 8 Desktop Runtime (x86 for OasisBot and x64 for the manager) must be installed. Use an existing profile or type a new one and open it. Configure the game in the original bot interface. The manager attempts to host that interface inside each profile tab.

The manager polls the selected account status after checking the bridge process ID and profile. This is not authentication; other local applications may connect to the bridge. The bridge listens only on loopback on an OS-selected port; discovery files are in `User/<profile>/`. Do not expose it to the network. This first version is experimental: embedding cross-process windows can fail or affect dialogs, focus and scaling. It has not been validated with a real game. Mobile control, LAN access, updates and native manager controls are not implemented yet.

Upstream OasisBot revision: `84fc7e6d4bdf511b911ee4106aa0d27577ca85a6`; SDUI revision: `a965d1943ba19e66171d82bab507f788f8d13f72`.
