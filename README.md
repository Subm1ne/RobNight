# Rob Night

A first-person stealth heist made in Unity by **Castamere Games** (Muhammed Can Ablay) for *Game Studio: AI in Game Development*.

Slip past guards who look, listen and search for you, steal three artifacts from the Halden City Museum and escape before dawn.

## Project

- Unity 6.6 (6000.6.4f1), Universal Render Pipeline, 3D, first person
- Guard AI: own C# finite state machine + Unity AI Navigation (NavMesh)
- Documents: `Docs/` (midterm GDD, AI Tool Plan, Technical and Production Plan)

## Rules

- `main` always opens and runs. Features are built on `feature/...` branches and merged when they run in Play mode.
- Large binaries (textures, audio, models) use Git LFS.
- AI-assisted scripts start with an `// AI-assisted:` comment. No API keys are ever committed.
