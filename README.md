# The Lost Heritage — Source Code (Team Silver Arrow)

**TMT3123 Computer Game Design and Development (Sem 1 2026/2027)** · FCSIT, Universiti Malaysia Sarawak (UNIMAS)  
**Platform:** Android Mobile (Landscape Full-Screen) · **Engine:** Unity 6.0 LTS (`6000.0.84f1`) & C#  
**UN SDG Alignment:** UN SDG 4 (Quality Education) — Target 4.7 (Sarawak Cultural Heritage)

> **Note:** This repository contains the **latest source code only** (Unity C# scripts, minimal Unity text scene/project config, Antigravity IDE settings, and active Python tooling). Binary art, audio, fonts, `.apk` builds, caches, and PDF deliverables are excluded via `.gitignore`.

## Code Architecture (`TheLostHeritage/Assets/_Project/Scripts/`)

`SampleScene.unity` contains the camera and three editable gallery layouts. `Game.cs` starts the main menu on Play, hides the layouts, and copies the selected room when a level starts. Without the optional art and audio files, the game still runs in Play Mode using stand-ins from `Art.cs`.

| Folder | Scripts | Responsibility |
|---|---|---|
| `Core/` | `Game.cs`, `Content.cs`, `Sound.cs`, `Art.cs` | Screen state flow, scoring, `PlayerPrefs` save/continue, story/level text & settings, audio + mute controller, resource loading & stand-in fallbacks |
| `UI/` | `UIKit.cs`, `ButtonInfo.cs`, `HoldButton.cs`, `MapSummaryModal.cs` | Version 2 Sarawak museum palette (`#2B1911` Belian Wood, `#8C1D18` Pua Kumbu Red, `#D9A441` Lamplight Gold, `#F5EBD6` Parchment Cream, `#1F4732` Rainforest Green, `#C9342C` Urgency Red), Cinzel Bold + Plus Jakarta Sans + JetBrains Mono typography, responsive `Expand` `CanvasScaler`, `Screen.safeArea` insets, sliders, windows, Level 1 Map Summary diagram popup & touch-hold controls |
| `Gameplay/` | `MuseumRoom.cs`, `Player.cs` | Gallery objects, player spawn, side-scrolling movement and 6-frame walk animation |
| `Screens/` | `MenuScreen.cs`, `StoryScreen.cs`, `LevelScreen.cs`, `EndingScreen.cs`, `RewardScreen.cs`, `CreditsScreen.cs` | Editorial Main Menu, 3-panel Intro/Outro, 3 museum rooms + 4-corner safe-area HUD/Journal/Help/Pause/Dark Belian Results, Secret Exit Chamber, Heritage Keeper Reward, scrollable Credits |
| `Puzzles/` | `PuzzleBase.cs`, `JournalPuzzle.cs`, `SlidePuzzle.cs`, `MatchPuzzle.cs` | Shared parchment timer window (`60s / 90s / 60s`) & scoring (`500 + 5×sec + 200 clean`), Journal page ordering (`I–III`), guaranteed-solvable 3×3 Pua Kumbu slide puzzle with `Moves` & `Show/Hide Numbers` toggle, clean 3-row Terabai classification with dashed slots |
| `_Project/Editor/` | `MuseumRoomEditor.cs`, `ProjectAutomation.cs` | Gallery navigation, importer setup, asset verification, `1920×1080` screenshot capture, and Android IL2CPP `.apk` builds |

## Editing the museum in Unity

1. Choose **The Lost Heritage → Open Museum** to open `Assets/Scenes/SampleScene.unity` and frame the Entrance Hall in 2D.
2. Select a numbered room in the Hierarchy. Use **Entrance**, **Textile**, or **Shield** in the Inspector to switch views.
3. Expand a room and move its child objects. Keep the explorer on the floor and the guardian, clue and display within walking distance. Save with **Ctrl+S**. Their positions determine where the player starts and interacts.
4. Press **Play** to start at the main menu. Choosing a room in the Inspector changes the editor view only.

Click a sign in the 2D Scene view to preview a hint, clue or mini-game. Select a numbered room and toggle **Show interaction markers** to hide the signs while editing. The map and puzzle previews use saved images from `Deliverables/Screenshots` when available. They do not run the game or affect progress.

During play, follow the arrow if the next objective is off screen. Walk up to a sign until it turns gold, then tap it or press **E** or **Space**. Examine the clue first to unlock **Play Puzzle**. The guardian offers an optional hint.

This source-only repository excludes the artwork. For a fresh checkout, restore the images listed in `Assets/_Project/Resources/FILE_NAMES.txt` as single sprites and choose **Open Museum** to reconnect missing pictures. Save the scene after relinking.

## Python Pipeline Scripts (`tools/`)
- `tools/generate_audio.py` — Standalone procedural calm & cute BGM loop (music box, felt piano, kalimba, ocarina) & museum Foley SFX synthesis (`.ogg`)
- `tools/generate_infographic.py` — High-resolution A3 Team Roles & Core Gameplay Infographic generator
- `tools/generate_deliverables.py` — Updated GDD (Times New Roman 12 pt, 1.5 spacing), Cover Page, AI Acknowledgement, Demo Script, `raw_files.zip`, & Presentation Guide generator

## How to Run in Unity & Antigravity IDE
1. Open this repository folder in **Antigravity IDE** to edit C# scripts under `TheLostHeritage/Assets/_Project/Scripts/`.
2. Open `TheLostHeritage/` in **Unity Hub** using **Unity 6.0 LTS (`6000.0.84f1`)**.
3. Open `Assets/Scenes/SampleScene.unity` and press **Play** (`A`/`D` or arrows to walk, `E`/`Space` to interact, `J` Journal, `H` Help, `Esc` Pause).
4. Optional art/audio/font files placed under `Assets/_Project/Resources/` following `FILE_NAMES.txt` are loaded automatically.

## Team Silver Arrow
- **Dayangku Siti Nurfatihah binti Awang Bungkong (`103835`)** — M1: Team Lead, Documentation & QA
- **Anastasia Jyntang Mau (`103315`)** — M2: Narrative, Heritage Research & Level Design
- **Rosaliny Lisa anak Roza (`106166`)** — M3: Gameplay Programmer
- **Siti Nur Amira binti Zulkiply (`107599`)** — M4: UI & Systems Programmer
- **Muhammad Afiqhaziq bin Mohd Taufiq (`105145`)** — M5: Art & Audio
