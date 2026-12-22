# Rob Night

**Castamere Games** (solo team: Muhammed Can Ablay)

*A night heist in a Victorian mansion: sneak past guards and cameras, steal the valuables, and when a guard catches you, talk your way out — a local AI model plays the guard and decides whether he believes your lie.*

Course: Game Studio: AI in Game Development, 2026 (final project).

**Download the game (Windows, about 450 MB):** [CastamereGames_Final_Build.zip](https://github.com/Subm1ne/RobNight/releases/download/v1.0/CastamereGames_Final_Build.zip)

---

## 1. How to run the build (clean Windows PC)

1. Unzip `CastamereGames_Final_Build.zip` anywhere (for example the Desktop).
2. Open the `RobNight` folder and double-click `RobNight.exe`.
   - If Windows SmartScreen says "Windows protected your PC", click **More info → Run anyway** (the build is not code-signed).
3. In the main menu choose **Begin the heist**. **How to play** and **Credits** are also in the menu; press **Tab** in game to see the controls, **Esc** to pause or quit.

The game runs without anything else installed. Without the AI model (step 2 below) the guard still answers, with written lines instead of generated ones.

**Needs:** Windows 10/11 64-bit, a DirectX 11/12 GPU, about 3 GB free disk (5 GB with the AI model), 8 GB RAM.

## 2. The AI feature: setting up the guard model (local, optional but recommended)

The "Who's there?" bluff runs a local language model through **Ollama**, on the player's own PC. No internet is needed during play and there is no API key.

1. Download and install Ollama for Windows: <https://ollama.com/download>.
2. Open a terminal (PowerShell) and download the model (about 1.9 GB, once):

   ```powershell
   ollama pull qwen2.5:3b
   ```

3. Leave Ollama running (it starts in the system tray after install) and start `RobNight.exe`.

The game talks to Ollama at `http://127.0.0.1:11434`. If Ollama is not running, the model is missing, the reply is late (8 s timeout) or the reply is invalid, the game uses its fallback lines and keeps going; it never freezes.

**What it does in play:** when a guard is sure he saw you, he calls out and you type an excuse. The model reads it and returns a verdict (believe, suspicious, reject) plus the guard's spoken line. *Believe* sends the guard back to his rounds and every guard leaves you alone for 15 seconds; *suspicious* gives you a second answer; *reject* starts a chase. The code checks the model's answer before using it (JSON shape, allowed verdicts, line length, no meta talk or non-Latin text, prompt-injection filter on the player's text).

**Measured on the development PC on 20 December (CPU only, no GPU offload):** reply time 1.7–5.6 s (about 2.5 s typical); model memory 2.2 GB while loaded (`ollama ps`).

**Licence:** Qwen2.5 3B is released under the Qwen Research License: fine for this class project, not for a game that is sold.

## 3. Controls

| Key | Action |
|---|---|
| WASD / mouse | Move / look |
| Shift | Run (loud) |
| Space | Jump |
| C (toggle) / Ctrl (hold) | Crouch |
| E (hold) | Steal, climb, hide, pick a lock, leave a hiding place |
| Left mouse / right mouse | Silenced pistol / aim |
| R | Reload |
| Q | Listen: see guards through walls for a few seconds |
| Tab | Controls |
| Esc | Pause (resume, settings, restart the night, main menu, quit) |

**Goal:** steal at least 5 of the 8 valuables (4 per floor) and climb back over the back-garden wall before 05:00.

## 4. Unity version and packages

- Unity **6000.6.12f1** (Unity 6), Universal Render Pipeline (URP 17.6), Windows 64-bit.
- Packages: AI Navigation 2.0.17, Input System 1.20.1, Cinemachine 6.6.0, Timeline 6.6.0, Recorder 5.1.8, ProBuilder 6.1.4, FBX Exporter 5.1.7, glTFast 6.22.0, uGUI 2.6.0, PrimeTween 1.4.11 (npm scoped registry), Unity Pipeline 1.2.0 (editor automation only).
- Large binary files (models, textures, audio) are stored with **Git LFS**: run `git lfs install` before cloning.
- The public repository leaves out the Unity Asset Store and Mixamo files, because their licences do not allow sharing the raw files. The scene therefore opens with missing guards, trees, pistol, arms and sounds; the downloadable build is complete.
- Open `Assets/_Project/Scenes/SC_Mansion.unity` and press Play. Mansion models were built in Blender (scripts in `Blender/scripts/`).

Third-party assets and their licences: `docs/AssetLicences.md` and the in-game Credits screen.

## 5. Known bugs

- The screen can turn white while a guard stands very close, mostly during the "Who's there?" talk. The text panel stays readable.
- A guard answer that needs two lines overlaps the excuse you typed.
- The first AI reply after starting the game can take up to about 6 s while Ollama loads the model; later replies are faster.
- On a slow PC the first reply may hit the 8 s timeout; the guard then answers with a fallback line.
- Lighting is fully real-time (about 100 lights, no baked lighting): on weak integrated GPUs the garden can drop below 60 FPS. Lower "Graphics quality" in Settings if needed.
- Doors behave as open for guard pathfinding; locked doors are only locked for the player.
