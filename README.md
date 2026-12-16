<p align="center">
  <img src="media/icon.png" width="110" alt="Wobble Diner icon">
</p>

<h1 align="center">Wobble Diner: Stack &amp; Serve</h1>

<p align="center">
  <b>A cozy arcade café game where every order is a balancing act.</b><br>
  Solo-developed mobile game · Unity 6 · live on Google Play
</p>

<p align="center">
  <a href="https://play.google.com/store/apps/details?id=com.yemregames.wobblediner"><img src="https://img.shields.io/badge/Google_Play-Download-34A853?logo=googleplay&logoColor=white" alt="Get it on Google Play"></a>
  <img src="https://img.shields.io/badge/Unity-6000.3_LTS-000000?logo=unity" alt="Unity 6">
  <img src="https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white" alt="C#">
  <img src="https://img.shields.io/badge/Android-IL2CPP_ARM64-3DDC84?logo=android&logoColor=white" alt="Android">
</p>

<p align="center">
  <img src="media/tray.jpg" width="200" alt="Keep the tray steady">
  <img src="media/day-timelapse.gif" width="200" alt="A café day, sped up">
  <img src="media/beach-bar.jpg" width="200" alt="Beach Bar">
</p>

> **About this repository:** Wobble Diner is a commercial game, so the full source code is private.
> This repo is a technical showcase: an overview of the game and the engineering behind it, plus
> [code samples](code-samples/) taken from the production codebase.

---

## The game

You are the waiter. Pick up pizzas, coffees, cakes and milkshakes, stack them on your tray and weave
between tables before the tower topples. The higher you stack, the more you earn — but one sharp turn
and everything comes crashing down.

- **Wobbling tower:** every item changes how the tray sways (weight, stability, height); a Balance Meter
  shows how close the tower is to falling, and saving it at the last moment counts as a *Close Call*.
- **Trip combo:** serving several tables in one trip multiplies the payout up to ×2.5 — the core
  risk/reward decision.
- **Recover:** when the tower falls you can catch the food and keep your tip streak.
- **Arcade idle café:** open new tables and stations, expand to a terrace and a second hall, hire helpers
  who serve small orders, upgrade tray, shoes and grip (visible on the character).
- **Short days with variety:** three-minute days, rush hours, VIP guests, a weekly food critic, regulars
  with favourite orders, daily specials, small mishaps (a broken machine, a rain puddle, a seagull).
- **Second venue:** move to the Beach Bar, where ice cream melts and cocktails wobble in the sea breeze.
- **Offline progress, story postcards, quests, weekly events, achievements; English and Turkish.**

## Tech stack

| Area | Details |
|---|---|
| Engine | Unity 6000.3 LTS, URP, Input System, C# (~150 scripts) |
| Platform | Android (IL2CPP, ARM64, min API 26), portrait, plays fully offline |
| Stack physics | Custom angular spring-chain simulation per item instead of stacked rigidbodies (stable, cheap on low-end phones); items become rigidbodies only when they fall |
| Architecture | ScriptableObject configs (items, venues, economy, days, events), service classes for systems, venue scenes loaded on top of a core scene, a remote-settings layer |
| Save system | Versioned save with migrations; offline earnings calculated from measured helper income |
| UI | Code-built UI kit (panels, modals, tweens), safe-area handling, 48 dp touch targets, off-screen order indicators |
| Audio | 22 sound effects generated procedurally by an editor tool, plus venue music |
| Testing | 30 automated play-mode test scripts (stack, economy, save migration, helpers, wind, day flow, UI layout …) and an in-game debug/performance panel |
| Balancing | Bot runs with beginner / average / expert profiles to measure pacing of each venue |
| Art | Low-poly models built in Blender, procedural character animation, AI-assisted store art |

## Code samples

| File | What it shows |
|---|---|
| [`StackWobble.cs`](code-samples/StackWobble.cs) | The spring-chain tower simulation: load-dependent stiffness, arrangement-dependent shake, collision boost, wind and spills, fixed sub-steps |
| [`TowerComboAndOffline.cs`](code-samples/TowerComboAndOffline.cs) | Trip-combo multiplier with a trip histogram for tuning; offline earnings based on measured helper income with a cap |

## Development process

Built solo from a game design document to a Google Play release: a grey-box prototype to test whether
carrying a wobbling stack is fun, then the arcade-idle core loop, the skill layer, automation and economy,
art, FTUE and finally store release. Every major system started with a research-backed design session,
and every step was tested in the editor (automated tests and bots) and on a phone.

I use AI as a development partner: Claude (Anthropic) connected to the Unity editor and Blender through
MCP helped write code, build tools, models and tests. Game design, direction, decisions and playtesting are mine.

## Author

**Yunus Emre Güngör** — Computer Engineering student, solo mobile game developer (Yemre Games)
· [GitHub](https://github.com/yemregungor) · [Google Play](https://play.google.com/store/apps/details?id=com.yemregames.wobblediner)

© Yemre Games. All rights reserved. Code samples are shared for portfolio purposes.
