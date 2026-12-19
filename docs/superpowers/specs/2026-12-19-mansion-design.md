# Rob Night: Mansion Environment Design

Date: 2026-12-19. Approved by Muhammed in chat on 2026-12-19.

## Intent

Rob Night is a first-person stealth heist (final project, Game Studio: AI in Game Development).
The setting changed from the midterm GDD's museum to a **night-time Victorian mansion in a rich
neighbourhood**. The player breaks in, steals valuables from both floors and escapes.

The environment comes first; mechanics follow once the mansion looks good. The user's top priority
for this step is that it looks **very high quality**.

Hard deadline: playable build on 2026-12-22 (demo day, feature freeze), final submission 2026-12-25.
The mansion must leave enough time for player, guards, AI feature, menus and build.

## Look (from the user's reference images)

- **Exterior** (reference 2): two-storey Victorian mansion, red brick walls, white trim and cornices,
  black hip roof, front gables with round windows, bay sections with curved balconies and iron railings,
  double front doors, wall lanterns, chimney.
- **Mood** (references 3 and user's words): night, but **not dark**. A wealthy, *secured* house with
  dim lights left on: warm interior lamps and sconces, lit windows, garden and street lamps, cool blue
  moonlight, light fog. Readable for stealth play, never pitch black, not horror.
- **Interior hall** (reference 1): dark wood panelling, grand double staircase meeting at an upper
  gallery, carved balustrades, crystal chandelier, tall windows. Inspired by the reference's mood and
  materials only; the layout and details are our own, not a copy of any game.

## Goals

- Playable exterior garden + two playable floors, all walkable with first-person controller scale
  (doors ≥ 1.0 m wide × 2.2 m high, corridors ≥ 1.4 m, stairs ~18 cm rise / 28 cm run, ceilings ~3.2 m).
- Valuables on **both** floors (3–4 in total; exact count decided with mechanics).
- Clean collision and NavMesh-friendly floors so guards can path everywhere the player can.
- Runs smoothly on a lab PC (target 60 fps at 1080p on mid hardware).

## Non-goals / anti-goals

- No enterable neighbouring houses: they are background silhouettes only.
- No horror look (no decay, no grime overload, no total darkness).
- No paid assets. Free/CC0 or assets the user already owns only.
- Not a copy of any existing game's mansion layout or assets.

## Layout

**Grounds**: walled/iron-fenced plot. Front garden with curving brick path, low hedges, flower beds,
benches, lamp posts and front gate (locked, scenery). Back garden smaller: player start point, climbs
in over the back wall. Street with lamps and silhouettes of other mansions outside the fence.

**Ground floor**: Grand Hall (double staircase, chandelier) · Dining Room · Library / Study ·
Kitchen + service corridor (back entrance, links to back garden).

**Upper floor**: Gallery around the hall's upper level · Master Bedroom · Office with safe ·
one connecting corridor.

Rooms connect in a loop where possible (hall ↔ dining ↔ kitchen ↔ service corridor ↔ library ↔ hall)
so stealth has more than one route.

## Approaches considered

1. **Blender-built architecture + CC0 textures/props + Unity lighting** (chosen). Claude scripts the
   shell, trims, stairs, balustrades, windows and roof in Blender (headless bpy), textured with
   Poly Haven CC0 PBR materials; furniture from Poly Haven models plus free or user-owned Asset Store
   props; lighting, fog and post-processing in Unity URP. Highest control over the look for free.
2. Free Asset Store mansion packs: rejected by the user as not good-looking enough.
3. ProBuilder greybox only: fastest, but cannot reach the requested look.

## How it gets made (decided)

- Blender 5.3.1 (Steam install), driven headless with Python scripts stored in `Blender/scripts/`;
  each step renders a preview PNG for review before export.
- Export FBX to `Assets/_Project/Art/Models/Mansion/`. Modular pieces (wall segments, window frames,
  trim, balusters) exported once and instanced, not one giant mesh.
- Poly Haven CC0 textures and models downloaded into `Assets/_Project/Art/Textures/PolyHaven/` and
  `.../Models/PolyHaven/`, each listed in the asset/licence table for the report and credits.
- Unity URP: night skybox + moon directional light, baked lighting for static architecture with a few
  realtime lights, light probes and reflection probes, URP fog, post-processing volume (bloom,
  tonemapping, colour grading, vignette, ambient occlusion).
- Review loop: exterior + Grand Hall first, screenshots to the user for approval, then the other rooms.

## Left to the builder

Exact room dimensions, furniture placement, light counts and intensities, texture choices within the
palette (red brick, white trim, black roof; dark wood, deep red/green fabrics, brass), poly budgets,
and which owned Asset Store props fill gaps.
