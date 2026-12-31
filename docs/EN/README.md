<p align="center"><img src="../images/icons/voltra-logo.png" width="84" height="84" alt="Voltra logo" /></p>

[RU Русский](../../README.md) • **EN English**

# Voltra

Windows 10 and 11 app that prepares your PC for a game session and restores settings after exit.

- <img src="../images/icons/nav_home.png" width="16" height="16" alt="" /> **Home** — quick start, PC summary, VRR status, and external game attach
- <img src="../images/icons/nav_games.png" width="16" height="16" alt="" /> **Games & Mods** — filters, favorites, hidden list, alternate .exe, and per-session frame generation archives
- <img src="../images/icons/nav_system.png" width="16" height="16" alt="" /> **System & Memory** — two process columns (active and throttled), VPN / DPI protection, and shader cache guard (4–30 GB)
- <img src="../images/icons/nav_power.png" width="16" height="16" alt="" /> **Power & Clock Limits** — stock GPU power limit (
nnvidia-smi), CPU ceiling (powercfg), and external tweak check
- <img src="../images/icons/nav_settings.png" width="16" height="16" alt="" /> **Reports & Settings** — themes, 75–100% opacity, RU / EN language, FPS logs, and update checks
- <img src="../images/icons/nav_contacts.png" width="16" height="16" alt="" /> **Contacts** — project channel, feedback, and links to docs

## Interface

**Home**

![Home](../images/home.png)

**Games & Mods**

![Games & Mods](../images/games.png)

**System & Memory**

![System & Memory](../images/system.png)

**Power & Clock Limits**

![Power & Clock Limits](../images/power.png)

**Disclaimer & Risks**

![Disclaimer & Risks](../images/power-disclaimer.png)

### Themes

**AMOLED**

![AMOLED](../images/theme-amoled.png)

**Light Clean**

![Light Clean](../images/theme-light.png)

**Custom**

![Custom](../images/theme-custom.png)

## Quick Start (Windows)

1. Open **Releases** and download the single `Voltra.exe` file from **Assets**.
2. Run `Voltra.exe` from any folder. If .NET 8 Desktop Runtime x64 is missing, Windows prompts you to open the official Microsoft download page.
3. If `Voltra.exe` sits next to existing `Logs` and `Mods` folders, it picks them up automatically. Otherwise `Documents\Voltra\Logs` and `Documents\Voltra\Mods` are created only when you choose.

> **Important:** Voltra never installs kernel (Ring0) drivers, never edits GPU voltage curves directly, never bundles third-party `.exe` files, and never closes active VPN or DPI tunnels (`winws`, `winws2`, `goodbyedpi`, `zapret2`, `v2rayN`, `v2rayTun`, `AmneziaWG`, `WireGuard`, `OpenVPN`, `NekoRay`, `Clash Verge`, `Hiddify`).

## How It Works

`Launch game or launcher -> Confirm live PID -> Apply session profile -> Auto-restore on exit`

1. When launched from Home or through an external launcher, Voltra waits for the real game process (up to 300 seconds).
2. When frame generation or attached mods are active, the native Windows timer resolution stays untouched.
3. After the game closes, the power plan, timer resolution, and temporary files restore automatically.

## Tray & Features

- **Tray:** quick window restore, session state toggle, and clean exit with active session rollback.
- **Games & Mods:** grouping into single-player, co-op, hybrid, and online anti-cheat titles; favorites, hidden list, alternate `.exe`, and per-session frame generation archives (`ModOverlay.lock` + `*.gb_bak`).
- **System, Memory & Power:** Custom process mode, shader cache guard (4–30 GB), and full-screen power section notice with external utility and limit checks.
- **FPS Logs:** reads existing logs from CapFrameX, PresentMon, MSI Afterburner / RTSS, and Fraps.
- **Appearance & Updates:** 5 themes (75–100% opacity), RU | EN languages, and update checks via GitHub Releases.

## Documents & License

Distributed under **All Rights Reserved (Source-Available)** — source code in the Release branch is open for viewing and local builds.

- [Terms of Use](../TERMS.md)
- [Disclaimer](../DISCLAIMER.md)
- [Code Reuse Permission](../PERMISSION.md)