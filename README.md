# Goat Hunting — v2.0 (Refactored & Enhanced)

A top-down arcade hunting shooter built with **C# and WinForms (.NET 8)**. You play a
hunter defending against waves of goats that home in from every edge of the forest. Shoot
them before they reach you, chain kills for combo multipliers, land headshots, climb the
leaderboard, and unlock achievements.

This repository is a **refactor and enhancement** of the original
[FP‑PBO‑GoatHunting](https://github.com/bwbrad05/FP-PBO-GoatHunting-Newest) student project.
The original gameplay concept is fully preserved — the game was *transformed*, not rewritten
from scratch.

> **A note on language.** The improvement brief was written for "Java", but the actual
> repository is a C#/WinForms project. Porting WinForms to Java would have meant a
> from‑scratch rewrite in a different UI toolkit — exactly what the brief said *not* to do, and
> it would have broken every existing mechanic. The right reading of "transform, don't rewrite"
> is therefore to refactor **in place, in C#**. All modern best‑practice goals from the brief
> (SOLID, separation of concerns, configurability, performance) apply identically.

---

## How to build and run

**Requirements:** Windows + .NET 8 SDK (`net8.0-windows`; WinForms is Windows‑only).

```bash
cd GoatHunting
dotnet run
```

Or open `GoatHunting.csproj` in Visual Studio 2022 and press **F5**.

Save files (high scores, settings, lifetime stats, achievements) are written to
`%LocalAppData%\GoatHunting\` as small JSON files.

### Controls

| Action            | Keys                      |
|-------------------|---------------------------|
| Move              | Arrow keys **or** WASD    |
| Shoot             | Spacebar (hold to fire)   |
| Pause / back      | Esc                       |
| Menus             | Mouse                     |

---

## Project structure

The original game lived in a handful of files where one `GameForm` did nearly everything.
The refactor groups code by responsibility, so each folder maps to one concern from the brief
(game logic / rendering / UI / audio / input / entity behaviours / resources / configuration):

```
GoatHunting/
├── Config/         GameConfig (all tunables), GameSettings (persisted volume)
├── Core/           Vec2, Direction, InputState, AssetManager, GameWorld (sim core),
│                   ScoreManager, DifficultyManager, SessionStats
├── Entities/       Entity base, Player, Goat, Bullet, GoatBehavior (AI strategies)
├── Effects/        ParticleSystem, FloatingText, ScreenShake
├── Audio/          WavSynth (procedural sound), AudioManager (centralised)
├── Persistence/    Storage, HighScoreManager, StatisticsManager, AchievementManager
├── UI/             UiTheme, PaintedButton, GameSurface, MainForm, GameForm,
│                   HighScoreForm, SettingsForm
├── Resources/      Sprite PNGs (preserved from the original)
└── Program.cs      Entry point
```

Roughly **3,300 lines** across **35 focused files**, versus the original's small set of large,
multi‑purpose files.

---

# Phase 1 — Repository audit

### Strengths of the original

- It worked and was genuinely fun: arrow‑key movement, directional shooting, homing goats,
  a health bar, a kill counter, a main menu, game‑over + restart, and basic high‑score saving
  were all present.
- Sprite assets were embedded as project resources, so the build was self‑contained.
- A four‑direction sprite sheet was already animated for the player.

### Weaknesses found

1. **Hardcoded absolute save path.** High scores were written to
   `C:\ITS\Semester 3\PBO\...\highscore.txt` — a path that only exists on the original
   author's machine, so saving silently failed for everyone else.
2. **One "god class".** `GameForm` handled input, the loop, spawning, collisions, rendering,
   scoring and UI together (~400 lines) — a Single Responsibility violation that made the code
   hard to read, test or extend.
3. **Per‑entity `PictureBox` rendering.** Each goat, bullet and the player was a WinForms
   control added to and removed from the form every frame. Combined with **unbounded goat
   spawning** (3 goats every 3 seconds, *forever*, with no cap) this leaked controls and memory
   and collapsed the frame rate over time.
4. **A timer per bullet.** Every bullet spun up its own `System.Windows.Forms.Timer`. Dozens of
   timers competed on the UI thread.
5. **A new `Bitmap` allocated every frame.** `Player.UpdateSprite()` cropped a fresh bitmap from
   the sprite sheet on every tick, generating constant garbage for the GC.
6. **Frame‑dependent movement.** Speeds were "pixels per frame", so the game ran faster or slower
   depending on the machine and load.
7. **Magic numbers everywhere** — speeds, sizes, spawn timings and damage were scattered literals.
8. **Naïve AI** — goats only walked straight at the player, with messy double‑removal/dispose logic.
9. **Missing modern features** — no audio, pause, settings, real leaderboard, difficulty curve,
   combo/accuracy scoring, particles, or screen feedback. Dead commented‑out code remained.

### Opportunities (the roadmap that follows)

A single double‑buffered surface, a delta‑time loop, pooled bullets/particles, a capped and
ramping difficulty system, a strategy‑based goat AI, a centralised audio manager, a persistent
JSON leaderboard, achievements/statistics, and a cohesive painted UI.

---

# Phases 2–8 — What changed, and why

Each item below follows the brief's requested format: **why it was needed**, the
**architectural improvement**, and the **gameplay benefit**.

## Architecture (Phase 2)

**Single render surface + thin host forms.** `GameForm` is now a thin shell that owns the
window, a state machine (Playing / Paused / Settings / GameOver) and overlays; *all* simulation
lives in `GameWorld`. *Why:* the god class violated SRP. *Architecture:* one class, one reason
to change. *Benefit:* features like pause and the game‑over screen slot in without touching
gameplay code.

**Configuration extracted.** Every tunable lives in `GameConfig` (window size, player/goat/bullet
sizes and speeds, spawn ramp, scoring values, effect strengths, pool sizes). *Why:* magic numbers
are unmaintainable. *Benefit:* the whole game can be re‑balanced from one file.

**SOLID via the Strategy pattern for AI.** `IGoatBehavior` has `Homing`, `Wandering` and
`Flanking` implementations selected by difficulty. *Why:* extend behaviour without editing `Goat`.
*Benefit:* varied, less predictable hunting.

## Gameplay feel (Phase 3)

- **Muzzle flash, hit bursts, death puffs and spawn pops** via a pooled `ParticleSystem`.
- **Screen shake** with a trauma model — small on hits, larger on kills, largest when the player
  is hurt.
- **Better AI** — sine‑weave wanderers and curved flankers join the homing goats; goats keep a
  stop distance so they no longer stack on the player.
- **Difficulty progression** — `DifficultyManager` ramps spawn rate, goat speed and the alive‑goat
  cap over ~90 seconds (Newbie → Hunter → Veteran → Legend). *Benefit:* an easy start that grows
  genuinely tense, replacing the old "spawn forever until it lags" model.
- **Deep scoring** — combo multiplier (chained kills, capped ×5), streak milestone bonuses,
  headshot bonus (top 38 % of a goat), and an accuracy bonus awarded at game over.

## Modern features (Phase 4)

Polished animated **main menu**; **pause menu** (Resume / Settings / Restart / Main Menu);
**game‑over screen** showing final score, accuracy, goats hunted, headshots, best combo and time
survived, with inline name entry; a **persistent JSON leaderboard** (top 10); and a **settings
menu** for music/SFX volume, reachable from both the main menu and mid‑game.

## Visual polish (Phase 5)

A single `UiTheme` defines the palette, cached fonts and rounded‑rect/gradient/shadow helpers so
every screen is consistent. Custom **`PaintedButton`** controls animate on hover (grow + glow),
**floating score pop‑ups** rise and fade on each kill, and a redesigned **HUD** shows a health
bar, score, kills, accuracy, difficulty level, time and a live combo meter.

## Audio (Phase 6)

A centralised **`AudioManager`** plays distinct cues for shooting, hits, kills, combos, UI, game
over and achievements, plus a looping music bed. Crucially, **all sound is synthesised in memory**
by `WavSynth` (sine/square/saw/noise waveforms → 16‑bit WAV), so the game needs **no audio asset
files at all** and volume is baked per‑build (WinForms' `SoundPlayer` has no volume API).

## Performance (Phase 7)

- **One double‑buffered `GameSurface`** drawn via GDI+ `OnPaint` replaces dozens of per‑frame
  `PictureBox` controls → no flicker, no control churn.
- **Object pooling** for bullets and particles → near‑zero per‑frame allocation.
- **No per‑frame bitmap allocation** — the player sprite is now blitted from a single cached sheet
  using a source rectangle.
- **One delta‑time loop** (`Stopwatch`‑based) replaces the per‑bullet timers; speeds are in
  px/second, so the game runs identically on any machine.
- **Capped entity counts** keep CPU and memory flat no matter how long you play.

## Extra features (Phase 8)

**Achievements** (First Blood, Goat Hunter, Sharpshooter, Combo Master, Headhunter, Survivor,
Centurion) with unlock toasts; and **lifetime statistics** (total goats, lifetime accuracy, total
playtime, games played, highest score) shown on the high‑score screen. All persist as JSON.

---

# Phase 9 — Code‑quality notes

- **Runnable & non‑breaking.** Every original mechanic is intact: arrow/WASD movement, Space to
  shoot in the facing direction, homing goats that damage on contact, a health bar, a kill count,
  high‑score persistence, the main menu and game‑over/restart. Each was re‑implemented on a
  cleaner foundation rather than removed.
- **Beginner‑friendly for PBO evaluation.** Nullable reference types are intentionally disabled to
  avoid a wall of warnings; names are descriptive; every non‑obvious class carries a short XML
  `<summary>` explaining *why* it exists, not just what it does. The patterns used (Strategy,
  object pooling, a simple state machine, a single config object) are standard OOP teaching
  material.
- **Maintainable & scalable.** Folder‑per‑concern structure, one tunable file, and clear seams
  (e.g. add a new `IGoatBehavior`, a new achievement definition, or a new sound in one place).

---

## Credits

Original concept and sprite art: the **FP‑PBO Goat Hunting** team. Refactor, architecture,
gameplay systems, audio synthesis, UI and feature work: v2.0 enhancement pass.
