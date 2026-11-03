const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, Table, TableRow, TableCell,
  WidthType, ShadingType, ImageRun, AlignmentType, PageBreak, TableOfContents,
  Footer, PageNumber, LevelFormat, BorderStyle,
} = require("docx");

const FONT = "Calibri";
const NAVY = "1F2A44";
const CONTENT_W = 9638; // A4 with 2 cm margins
const PROMPT_LOG = "https://docs.google.com/spreadsheets/d/16z4om0aAYMbvnDvEr379xjRxh_JFL7WaWeb7FNT1U1I/edit";
const REPO = "https://github.com/Subm1ne/RobNight";
const BOARD = "https://github.com/users/Subm1ne/projects/1";

// "**bold**" inline markup -> runs
function runs(text, opts = {}) {
  return text.split(/(\*\*[^*]+\*\*)/).filter(Boolean).map((part) =>
    part.startsWith("**")
      ? new TextRun({ text: part.slice(2, -2), bold: true, ...opts })
      : new TextRun({ text: part, ...opts }));
}
const P = (text, opts = {}) => new Paragraph({ children: runs(text), spacing: { after: 120 }, ...opts });
const H1 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(text)] });
const H2 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(text)] });
const H3 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(text)] });
const bullets = (items) => items.map((t) => new Paragraph({ numbering: { reference: "bul", level: 0 }, children: runs(t), spacing: { after: 60 } }));
const pageBreak = () => new Paragraph({ children: [new PageBreak()] });
const todo = (text) => new Paragraph({
  spacing: { before: 80, after: 160 },
  border: { left: { style: BorderStyle.SINGLE, size: 18, color: "E0A526", space: 8 } },
  shading: { type: ShadingType.CLEAR, color: "auto", fill: "FFF3D6" },
  children: [new TextRun({ text: "TO DO (Muhammed): ", bold: true, color: "7A4F00" }), ...runs(text, { color: "7A4F00" })],
});

// "name.png" is read from diagrams/, a path containing "/" from Docs/
const imagePath = (file) => (file.includes("/") ? path.join(__dirname, "..", file) : path.join(__dirname, "diagrams", file));

function image(file, w, h, caption) {
  const out = [new Paragraph({
    alignment: AlignmentType.CENTER, spacing: { before: 120, after: 60 },
    children: [new ImageRun({ type: "png", data: fs.readFileSync(imagePath(file)), transformation: { width: w, height: h } })],
  })];
  if (caption) out.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 }, children: [new TextRun({ text: caption, italics: true, size: 18, color: "555555" })] }));
  return out;
}

function table(header, rows, widths) {
  const total = widths.reduce((a, b) => a + b, 0);
  const scale = CONTENT_W / total;
  const w = widths.map((x) => Math.floor(x * scale));
  w[w.length - 1] += CONTENT_W - w.reduce((a, b) => a + b, 0);
  const border = { style: BorderStyle.SINGLE, size: 4, color: "B0BEC5" };
  const borders = { top: border, bottom: border, left: border, right: border };
  const cell = (text, i, head) => new TableCell({
    width: { size: w[i], type: WidthType.DXA }, borders,
    shading: head ? { type: ShadingType.CLEAR, color: "auto", fill: NAVY } : undefined,
    margins: { top: 60, bottom: 60, left: 100, right: 100 },
    children: String(text).split("\n").map((line) => new Paragraph({ children: runs(line, head ? { bold: true, color: "FFFFFF", size: 19 } : { size: 19 }) })),
  });
  return new Table({
    width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: w,
    rows: [...(header ? [new TableRow({ tableHeader: true, children: header.map((t, i) => cell(t, i, true)) })] : []),
      ...rows.map((r) => new TableRow({ children: r.map((t, i) => cell(t, i, false)) }))],
  });
}
const gap = () => new Paragraph({ spacing: { after: 120 }, children: [] });

// Borderless grid of images with a caption under each one
function imageGrid(items, cols, w, h) {
  const colW = Math.floor(CONTENT_W / cols);
  const none = { style: BorderStyle.NONE, size: 0, color: "FFFFFF" };
  const borders = { top: none, bottom: none, left: none, right: none };
  const rows = [];
  for (let i = 0; i < items.length; i += cols) {
    rows.push(new TableRow({
      children: Array.from({ length: cols }, (_, c) => {
        const it = items[i + c];
        return new TableCell({
          width: { size: colW, type: WidthType.DXA }, borders,
          margins: { top: 60, bottom: 120, left: 60, right: 60 },
          children: it ? [
            new Paragraph({ alignment: AlignmentType.CENTER, children: [new ImageRun({ type: "png", data: fs.readFileSync(imagePath(it.file)), transformation: { width: w, height: h } })] }),
            new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 60 }, children: [new TextRun({ text: it.caption, italics: true, size: 17, color: "555555" })] }),
          ] : [new Paragraph({ children: [] })],
        });
      }),
    }));
  }
  return new Table({ width: { size: colW * cols, type: WidthType.DXA }, columnWidths: Array(cols).fill(colW), rows });
}

// ---------------- content ----------------
const cover = [
  new Paragraph({ spacing: { before: 2400, after: 120 }, alignment: AlignmentType.CENTER, children: [new TextRun({ text: "ROB NIGHT", bold: true, size: 80, color: NAVY })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 600 }, children: [new TextRun({ text: "One night. Three artifacts. No second chances.", italics: true, size: 28, color: "B7791F" })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 120 }, children: [new TextRun({ text: "Midterm: Game Design Document, AI Tool Plan and Technical & Production Plan", size: 26 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 1000 }, children: [new TextRun({ text: "Game Studio: AI in Game Development", size: 24, color: "555555" })] }),
  table(null, [
    ["**Team**", "Castamere Games"],
    ["**Member and roles**", "Muhammed Can Ablay (solo team, approved by the instructor): producer, game designer, gameplay and AI programmer, level designer, technical artist, audio"],
    ["**Date**", "07.11.2026"],
    ["**Engine**", "Unity 6.6 (6000.6.4f1), URP, C#"],
    ["**Repository**", REPO],
    ["**Prompt log**", PROMPT_LOG],
  ], [25, 75]),
  pageBreak(),
];

const disclosure = [
  H1("About this document"),
  P("This document combines the three written midterm deliverables, as allowed by the guideline: **Part I** is the Game Design Document (sections 1–11), **Part II** is the AI Tool Plan (Parts A–D) and **Part III** is the Technical and Production Plan."),
  H3("AI disclosure"),
  ...bullets([
    "All design decisions (game idea, 3D first person, guard AI instead of an LLM, tools, scope) are my own. They are recorded with dates in the prompt log.",
    "**AI-assisted text:** Parts I, II (A, B) and III were drafted with Claude (Anthropic) from my decisions and then reviewed and edited by me.",
    "**AI-assisted diagrams:** the core loop, state machine, level map, UI wireframes and class diagram were drawn with Claude's help (SVG) from my design.",
    "**AI-generated images:** the mood board and the Lady in Green painting were generated by me with a local image model (Part II, D). The image prompts were drafted with Claude.",
    "**My own writing:** Part II, C (Limits and risks) is my own text, only proofread with Claude. Part II, D describes an experiment I ran myself; the table was filled in with Claude's help from my results.",
  ]),
  H3("Contents"),
  ...bullets([
    "**Part I – Game Design Document:** 1. Title page · 2. One-page summary · 3. Core gameplay · 4. Mechanics and systems · 5. In-game AI design · 6. World, story and characters · 7. Level and content design · 8. Art and audio direction · 9. User interface · 10. Scope · 11. References",
    "**Part II – AI Tool Plan:** A. AI in the game · B. AI in my workflow · C. Limits and risks · D. Evidence of a first test",
    "**Part III – Technical and Production Plan:** technical setup · production schedule · task split · risks",
  ]),
  pageBreak(),
];

const gdd = [
  H1("Part I – Game Design Document"),
  H2("1. Title page"),
  P("See the cover page: **Rob Night** by **Castamere Games**, Muhammed Can Ablay (all roles), 07.11.2026."),

  H2("2. One-page summary"),
  P("**Elevator pitch.** Rob Night is a first-person stealth heist set in a city museum after closing time. Slip past guards who look, listen and search for you, steal three priceless artifacts and escape before dawn."),
  table(["Item", "Description"], [
    ["Genre", "First-person stealth / heist"],
    ["Platform", "PC (Windows), keyboard and mouse"],
    ["Target player", "16+, players who enjoy short stealth and puzzle games and like planning a route and reading enemy behaviour"],
    ["Play time", "5–10 minutes per run (8:00 in-game timer), designed to be replayed for a better rating"],
  ], [25, 75]),
  gap(),
  P("**Three unique selling points**"),
  ...bullets([
    "**Guards you can read.** Every guard shows what it is thinking (? = suspicious, ! = chasing) and says it out loud. The player always knows why they were seen, so failure feels fair.",
    "**Light and sound are your tools.** Dark corners hide you, running is loud, a thrown coin pulls a guard away. Every step is a decision.",
    "**A short, tight heist.** One detailed museum floor, three targets, many routes. A run takes minutes, so trying a smarter route is always tempting.",
  ]),

  H2("3. Core gameplay"),
  ...image("core_loop.png", 640, 256, "Figure 1 – Core loop"),
  P("**Player goal.** Steal the Sun Mask, the Azure Tear and the Lady in Green, then reach the getaway van in the loading dock."),
  P("**Win condition.** All 3 artifacts stolen and the player reaches the exit van before the dawn timer (8:00) ends."),
  P("**Lose conditions.** A chasing guard gets within 1.2 m of the player (caught), or the timer reaches 0:00 (dawn, the day shift arrives)."),
  P("**Controls**"),
  table(["Input", "Action"], [
    ["W A S D", "Move"],
    ["Mouse", "Look"],
    ["Left Shift (hold)", "Sprint: fast but loud, uses stamina"],
    ["Left Ctrl / C (toggle)", "Crouch: slow and quiet, smaller silhouette"],
    ["E (hold)", "Interact / steal an artifact"],
    ["F", "Flashlight on / off (helps you see, makes you more visible)"],
    ["Q", "Throw a coin to make a distraction noise (should have)"],
    ["Tab", "Show objectives"],
    ["Esc", "Pause menu"],
  ], [30, 70]),

  H2("4. Mechanics and systems"),
  table(["Mechanic", "Rules", "Values to tune"], [
    ["Movement", "Walk by default, crouch for silence, sprint to escape. Sprint uses stamina.", "walk 3.0 m/s · crouch 1.6 m/s · sprint 5.5 m/s · stamina 5 s · regen delay 1.5 s"],
    ["Noise", "Every footstep and action sends a NoiseEvent with a radius. Guards inside the radius hear it.", "walk 4 m · crouch 1 m · sprint 10 m · steal finish 5 m · coin 8 m"],
    ["Visibility", "A 0–1 value from light zones around the player. Higher means guards see you from further away.", "dark 0.25 · lit 1.0 · flashlight +0.5 · crouch ×0.8"],
    ["Guard vision", "A cone in front of the guard. The player is seen if inside the cone, in range and not blocked (raycast).", "FOV 90° · range 12 m × visibility (min 3 m) · check 10× per second"],
    ["Suspicion", "Each guard has a 0–100 meter. Seeing or hearing the player fills it, time empties it. Thresholds change the guard state.", "+40/s × visibility · noise up to +30 · decay 10/s · Suspicious at 30 · Chase at 100"],
    ["Stealing", "Hold E at a display case. Releasing cancels. Finishing makes a noise.", "steal time 2.5 s · noise 5 m"],
    ["Guards", "Three guards with different profiles (speed, eyesight, hearing, patience).", "patrol 1.8 · investigate 2.5 · chase 5.0 m/s · catch 1.2 m · lose sight 3 s · search 12 s · alert radius 15 m"],
    ["Dawn timer", "Counts down from 8:00. At 1:00 the music changes and lights flicker as a warning.", "start 8:00 · warning at 1:00"],
    ["Coins (should)", "Throw a coin to make noise where it lands. Guards investigate it.", "3 coins · throw distance 10 m"],
    ["Hiding spots (should)", "Curtains and closets set visibility to 0. A guard who saw you enter will still check.", "4 spots"],
    ["Rating", "Shown on the result screen.", "Ghost: never spotted · Shadow: spotted ≤ 2 times · Smash & Grab: otherwise"],
  ], [18, 44, 38]),

  H2("5. In-game AI design"),
  P("**Technique.** Each guard is controlled by a **finite state machine (FSM)** written in my own C#. Movement uses **pathfinding** with Unity's AI Navigation package (NavMesh). A **perception** component gives the FSM its input: a vision cone with raycasts and hearing through noise events. No LLM or machine learning runs in the game."),
  ...image("guard_fsm.png", 640, 362, "Figure 2 – Guard state machine"),
  table(["State", "What the guard does", "Leaves the state when"], [
    ["Patrol", "Walks between its waypoints at 1.8 m/s, sometimes stops to look around. Suspicion slowly decays.", "Suspicion ≥ 30 or it hears a noise → Suspicious"],
    ["Suspicious (?)", "Stops, turns to the stimulus, says \"Who's there?\", walks to the noise or last glimpse at 2.5 m/s.", "Suspicion reaches 100 → Chase · nothing found after 6 s → Patrol"],
    ["Chase (!)", "Runs to the player at 5.0 m/s, shouts and alerts other guards within 15 m.", "Within 1.2 m → Caught · no sight for 3 s → Search"],
    ["Search", "Goes to the last known position, then checks 3 random reachable points nearby.", "Sees the player → Chase · 12 s timer ends → Patrol"],
  ], [18, 50, 32]),
  gap(),
  P("**Why it is fun and believable**"),
  ...bullets([
    "**Telegraphing:** the ? and ! icons, barks and music tell the player what the guard thinks. The player gets a moment to react before a chase starts.",
    "**No cheating:** guards only know what they saw or heard. They search the last known position, not the player's real position.",
    "**Personalities:** Bruno is slow but searches for longer, Ilse has sharp eyes but little patience, Otto has good hearing and talks to himself. The same FSM with different values (a GuardProfile ScriptableObject) makes them feel different.",
    "**Escalation:** after a chase, a guard stays alert for the rest of the run (suspicion fills 1.5× faster). Mistakes have a cost but do not end the run.",
    "**Readable rules:** light, sound and line of sight work the same way every time, so the player can learn and plan.",
  ]),
  P("**What happens when it fails (fallback)**"),
  ...bullets([
    "Target not reachable on the NavMesh → the guard goes to the nearest reachable point, then searches.",
    "Guard stuck (no movement for 3 s) → it recalculates the path to its next waypoint.",
    "Invalid or unknown state → the guard returns to Patrol. The game never freezes because of the AI.",
    "Unfair detection found in playtests (for example seen through a thin wall) → raycast layers and the vision range are tuned. Debug gizmos show the cone and paths in the editor.",
    "Performance: vision checks run 10 times per second, not every frame, and only for guards near the player.",
  ]),

  H2("6. World, story and characters"),
  P("**Setting.** The Halden City Museum, present day, one night. A modern museum in an old stone building: marble floors, glass cases, moonlight through tall windows, warm spotlights on the exhibits."),
  P("**Tone.** Tense and quiet, with a little humour from the guards' barks. Film-noir contrast between dark and light."),
  P("**Story.** Wren, a retired art thief, is pulled back for one last job by an anonymous buyer called \"The Curator\": three artifacts in one night, out before the day shift arrives at dawn. The briefing is a few text messages on the loading screen. The game is mechanic-driven, so the story stays short."),
  table(["Character", "Role"], [
    ["Wren (player)", "Silent first-person thief. Never seen, only heard through breathing and footsteps."],
    ["The Curator", "Off-screen buyer. Text messages at the start and the end."],
    ["Bruno (guard)", "Veteran guard. Slow, thorough, searches longer (16 s). Patrols the Ancient Hall and the lobby."],
    ["Ilse (guard)", "Young and sharp-eyed (vision range 14 m), gives up quickly. Patrols the Gem Room and the gallery."],
    ["Otto (guard)", "Old night watchman. Great hearing, slow walk, talks to himself, which gives away his position. Patrols storage, the lobby and the corridor."],
  ], [25, 75]),

  H2("7. Level and content design"),
  ...image("level_map.png", 620, 443, "Figure 3 – Museum ground floor with artifacts, patrol routes and hiding spots"),
  P("The player starts in the dark loading dock and can choose different orders and routes. The lit main lobby connects every room, so it is the most dangerous place. The dark storage room is a safe side route. The Security Office is locked in the must-have version. Disabling the cameras there is a nice-to-have feature."),
  table(["Category", "Content"], [
    ["Rooms (7)", "Loading Dock (start/exit), Storage, Main Lobby, Ancient Hall, Gem Room, Painting Gallery, Sculpture Corridor (+ Security Office, nice to have)"],
    ["Artifacts (3)", "Sun Mask (Ancient Hall), Azure Tear (Gem Room), Lady in Green (Painting Gallery)"],
    ["Enemies (3)", "Guards Bruno, Ilse and Otto, all on the same FSM with different GuardProfiles"],
    ["Props", "Display cases, paintings, statues, benches, curtains, closets, boxes, light zones"],
    ["Pickups (should)", "3 coins for distraction"],
    ["Dialogue", "Curator briefing (about 4 text messages) and the ending message · about 15 guard barks (\"Who's there?\", \"Must be the pipes again\", \"Stop right there!\", \"Where did you go…\")"],
  ], [25, 75]),

  H2("8. Art and audio direction"),
  P("**Style.** Grounded, realistic 3D in URP. Cool blue moonlight against warm amber spotlights on the exhibits. Light is not only mood but also gameplay: bright areas are dangerous, shadows are safe. The palette stays limited so the player can read the space at a glance."),
  P("**Mood board.** Generated with a local image model (see Part II, D). Each image shows one idea the game takes from it."),
  imageGrid([
    { file: "Images/Krea2_turbo_00121_.png", caption: "Cold moonlight through tall windows against warm display cases: the main lighting contrast." },
    { file: "Images/Krea2_turbo_00123_.png", caption: "A guard's flashlight in a long gallery: light gives the guard's position away." },
    { file: "Images/Krea2_turbo_00124_.png", caption: "Loading dock in the rain with one lamp and the van: noir mood for the start and exit." },
    { file: "Images/Krea2_turbo_00122_.png", caption: "One warm spotlight and dust turn a single artifact into the focus of a room." },
    { file: "Images/Krea2_turbo_00125_.png", caption: "Azure Tear concept: cold blue sparkle that contrasts with the warm gold of the Sun Mask." },
  ], 3, 180, 269),
  gap(),
  table(["Asset", "Source", "Made / generated / licensed"], [
    ["Museum interior (walls, floors, cases, props)", "Unity Asset Store interior / museum packs", "Licensed (Unity Asset Store EULA)"],
    ["Guard characters and animations", "Adobe Mixamo", "Licensed (free Mixamo characters and animations)"],
    ["Paintings, posters, some wall and floor textures, mood board", "Local image model in ComfyUI (Krea 2-based model + LoRA)", "Generated by me, then edited (crop, colour, tiling)"],
    ["UI (icons, menus, HUD)", "Made in Unity / an image editor", "Made by me"],
    ["Sound effects (steps, doors, glass, coins)", "Sound banks (for example Freesound, Sonniss GDC bundle)", "Licensed (license of each file noted in an asset list)"],
    ["Music (ambient tension loop, chase track, menu)", "Suno (free plan)", "Generated. Free plan = non-commercial use only. Will be replaced if the game is ever sold."],
    ["Guard barks", "My own voice recordings, pitched / filtered", "Made by me"],
  ], [32, 33, 35]),

  H2("9. User interface"),
  ...image("ui_wireframes.png", 640, 400, "Figure 4 – Wireframes: main menu, HUD, pause menu, result screen"),
  ...bullets([
    "**HUD** is minimal so the player watches the world, not the screen: artifact counter, dawn timer, centre dot, visibility eye, stamina bar, coins and the interaction prompt.",
    "**Guard state** is shown in the world above each guard (? / !), not on the HUD.",
    "**Result screen** shows time, artifacts, times spotted and the rating, with Play again / Main menu.",
  ]),

  H2("10. Scope"),
  table(["Must have (playable at the final)", "Should have", "Nice to have"], [
    [
      "One museum floor with 7 rooms\n3 artifacts, steal interaction\nWalk / crouch / sprint, flashlight\n2–3 guards with the full FSM (4 states)\nVision cone, hearing, suspicion meter\nNavMesh pathfinding\nDawn timer, win / lose\nHUD, main menu, pause, result screen\nBasic SFX and music",
      "Guard personalities (GuardProfile)\nAlerting nearby guards\nAlert escalation after a chase\nCoin distraction\nHiding spots\nGuard barks\nRating system\nFinal art pass and baked lighting",
      "Security Office: disable cameras\nRandomised artifact positions\nDifficulty levels\nLocal best-time board\nSecond floor or second museum",
    ],
  ], [36, 32, 32]),

  H2("11. References"),
  ...bullets([
    "Buckland, M. (2005). Programming Game AI by Example. Wordware Publishing. (finite state machines)",
    "Millington, I. (2019). AI for Games (3rd ed.). CRC Press. (decision making, pathfinding, perception)",
    "Rabin, S. (Ed.). Game AI Pro series. CRC Press. (stealth AI and perception chapters)",
    "Unity Technologies. AI Navigation package (com.unity.ai.navigation) documentation.",
    "Unity Technologies. Universal Render Pipeline (URP) documentation.",
    "Games used for genre inspiration only (no assets, names or levels taken): Thief: The Dark Project (Looking Glass Studios, 1998), Mark of the Ninja (Klei Entertainment, 2012), Dishonored (Arkane Studios, 2012).",
    "Tools: Claude (Anthropic), ComfyUI with a Krea 2-based image model, Suno, Adobe Mixamo, Unity Asset Store.",
  ]),
  pageBreak(),
];

const aiPlan = [
  H1("Part II – AI Tool Plan"),
  H2("Part A: AI in the game"),
  table(["AI feature", "What it does", "What drives it", "Why AI makes the game better"], [
    ["Guard decision making", "Guards patrol, get suspicious, chase and search, and alert each other.", "My own C# finite state machine (GuardBrain + GuardState classes)", "Stealth only works with opponents that react believably. The FSM creates tension and makes every run different, depending on what the player does."],
    ["Guard perception", "Guards see the player in a vision cone (depending on light) and hear noises.", "My own C# (Physics raycasts, NoiseSystem events, suspicion meter)", "Light and sound become tools. The player wins by understanding the AI, not by reflexes."],
    ["Pathfinding", "Guards find paths around walls and cases to a noise, the last known position or the player.", "Unity AI Navigation package (NavMesh, NavMeshAgent)", "Guards move naturally in a 3D building. Without it they would walk into walls or need hand-made paths."],
  ], [17, 27, 26, 30]),
  gap(),
  P("I deliberately do **not** use an LLM or another runtime AI model in the game. The guard AI must be predictable, fair and explainable, work offline and cost nothing. A classic FSM gives me full control over all of this."),

  H2("Part B: AI in my workflow"),
  table(["Task area", "Tool", "What I will use it for", "How I will check the output", "Cost and access"], [
    ["Coding (C#)", "Claude (Anthropic)", "Plan the script structure, draft parts of scripts (FSM base, perception), explain Unity APIs, help fix compile errors", "I read and understand every line before I keep it. Test in Play mode with debug gizmos. Small commits so I can go back. AI-assisted header comment in each script.", "Personal Claude subscription"],
    ["Art and textures", "ComfyUI with a Krea 2-based model and a LoRA (local, my own PC)", "Paintings for the gallery, posters, some wall and floor textures, mood board images", "Compare with the mood board for a consistent style. Check for artefacts (strange hands, fake text) and for designs that copy real objects. Tiling test in Unity. Edit / crop if needed. No artist names in prompts. Log my prompt and the expanded prompt.", "Free, runs offline on my GPU"],
    ["3D models and animation", "Unity Asset Store (not AI), Adobe Mixamo", "Museum environment, guard characters, walk / run / look-around animations", "Check license and polygon count. Test animations in the Animator with the guard speeds.", "Free or low-cost packs · Mixamo free with an Adobe account"],
    ["Audio (SFX)", "Sound banks (not AI)", "Footsteps, doors, glass, coin, alarm", "Check the license of every file and write it into an asset list.", "Free (CC0 / royalty-free packs)"],
    ["Music", "Suno (free plan)", "Ambient tension loop, chase track, menu music", "Listen in game: does it loop cleanly, fit the mood, stay under the SFX? Regenerate or cut if not.", "Free daily credits · non-commercial use only"],
    ["Writing and dialogue", "Claude", "Ideas for guard barks and Curator messages, English proofreading of documents", "I choose, shorten and rewrite the lines myself so they fit the characters. I keep the final say on tone.", "Personal Claude subscription"],
    ["Testing and debugging", "Claude + Unity Profiler (not AI)", "Explain error logs, suggest causes of bugs, make playtest checklists", "Reproduce the bug first, then confirm the fix in Play mode. Profiler numbers decide performance changes, not AI guesses.", "Subscription / free"],
    ["In-game runtime AI", "None (own C# FSM + NavMesh)", "Guard behaviour (see Part A)", "Debug gizmos, playtests, logs of state changes", "Free, works offline"],
  ], [13, 15, 24, 31, 17]),

  H2("Part C: Limits and risks"),
  H3("1. Where will I deliberately not use AI, and why?"),
  P("I deliberately do not use LLMs or machine learning models for the in-game guard AI. Stealth gameplay relies on clear readability, fairness and consistent, predictable enemy behaviour, so that the player can learn patterns and plan routes. The guards are controlled by a deterministic C# finite state machine (FSM) together with Unity's NavMesh pathfinding. The museum floor plan, artifact placement, stealth timing and overall game balance are also designed entirely by hand."),
  H3("2. What could go wrong and what is my fallback?"),
  ...bullets([
    "**Code errors or outdated APIs:** Claude may sometimes draft outdated Unity code or inefficient logic. **Fallback:** I review and test every line in Play mode with debug gizmos before committing. If a problem appears, I go back to the official Unity documentation and implement it manually.",
    "**Visual style mismatch:** AI-generated textures or paintings might look inconsistent or contain visual artefacts. **Fallback:** I crop and edit the generated images in an image editor, or fall back to standard URP materials and Unity Asset Store assets.",
    "**Audio and music looping:** Suno tracks may not loop cleanly or may not fit the tense atmosphere. **Fallback:** I cut and trim the audio in Audacity, or use royalty-free ambient audio from sound libraries (Freesound, Sonniss GDC bundle).",
  ]),
  H3("3. Who owns and can use the generated assets?"),
  ...bullets([
    "**Suno:** the music is generated on the free plan, which allows non-commercial use only. If the game is ever released commercially, all Suno tracks will be replaced with my own or licensed music.",
    "**Local image model:** runs on my PC in ComfyUI with a Krea 2-based open-weights model and a LoRA. The generated textures and paintings follow the licenses of that model and LoRA, which I check on their model pages before the final build. My prompts never use the names of real artists.",
    "**3D assets and animations:** Mixamo characters and animations are used under Adobe's Mixamo terms, and Unity Asset Store packs under the Unity Asset Store EULA.",
  ]),
  H3("4. How will I keep the work understandable to me?"),
  P("To keep full technical ownership and be able to explain my work:"),
  ...bullets([
    "Every AI-assisted C# script starts with a header comment that describes what the AI contributed.",
    "Code is developed in small commits on feature branches (feature/guard-fsm and so on).",
    "All prompts, iterations and design changes are recorded in date order in the prompt log.",
    "No code or system is merged into the main branch unless I understand exactly how it runs.",
  ]),

  H2("Part D: Evidence of a first test"),
  P("I generated the painting for the Lady in Green exhibit and five mood board images in one session with the local image model I plan to use for the game's paintings and textures. The prompt was drafted with Claude and run by me."),
  table(["Date", "Tool", "Prompt", "Result", "What it taught me"], [
    ["04.11.2026",
      "ComfyUI (local): Krea 2-based model (BSSDesire x Krea2) + darkbrush LoRA, Qwen3-VL prompt expansion, 8 steps, CFG 1.0, euler",
      "oil painting of a mysterious woman in a dark emerald green dress, renaissance portrait style, dramatic chiaroscuro lighting, soft moonlight from a side window, dark background, detailed canvas texture, visible brush strokes\nAvoid: text, watermark, signature, logo, blurry, deformed, extra fingers, bad anatomy",
      "840 × 1256 portrait, usable as the Lady in Green painting without edits (Figure 7). Hands and face came out clean.",
      "1. Style words (renaissance portrait, chiaroscuro, moonlight) are enough for a museum-quality look without naming any artist.\n2. The workflow rewrites my short prompt with a language model first, so I must log both my prompt and the expanded one.\n3. In the same session \"ancient golden mask\" gave a mask very close to a real historical artifact, so the Sun Mask needs an original description (sun rays) to avoid copying a real object."],
  ], [11, 19, 26, 17, 27]),
  ...image("Images/Krea2_turbo_00120_.png", 260, 389, "Figure 7 – First test: the Lady in Green painting"),
  pageBreak(),
];

const tech = [
  H1("Part III – Technical and Production Plan"),
  H2("Technical setup"),
  table(["Item", "Choice"], [
    ["Unity version", "Unity 6.6 (6000.6.4f1)"],
    ["Render pipeline", "Universal Render Pipeline (URP)"],
    ["Dimension / camera", "3D, first person"],
    ["Input", "New Input System (Input Actions asset)"],
    ["Packages", "Installed: URP, AI Navigation (NavMesh), Input System, UGUI / TextMeshPro. Added in week 9: ProBuilder (greybox). Optional: Cinemachine."],
    ["Target", "Windows PC build"],
  ], [25, 75]),
  gap(),
  P("**Repository:** " + REPO + " (private GitHub repository; the instructor is added as a collaborator so it can be opened). It contains the Unity 6.6 URP project with a sample scene that opens and runs, this document in Docs/, the .gitignore and the Git LFS settings."),
  todo("Add the instructor as a collaborator: repository Settings → Collaborators → Add people → the instructor's GitHub username."),
  P("**Branching rule:** main always opens and runs. Every feature is built on its own branch (feature/guard-fsm, feature/player-movement …) and merged into main only when it runs in Play mode without errors. Large binary files (textures, audio, FBX) are tracked with Git LFS."),
  P("**Folder structure and naming**"),
  table(["Folder", "Content"], [
    ["Assets/_Project/Scripts/{Player, AI, Core, UI, Interaction}", "All my C# scripts, one class per file"],
    ["Assets/_Project/Art/{Models, Materials, Textures, Generated}", "Art. All AI-generated images go to Generated/"],
    ["Assets/_Project/Audio/{SFX, Music}", "Sound and music"],
    ["Assets/_Project/{Prefabs, Data}", "Prefabs and ScriptableObjects (GuardProfiles)"],
    ["Assets/Scenes, Assets/Settings", "Scenes and URP settings (kept where the URP template created them)"],
    ["Assets/ThirdParty/", "Asset Store packs, kept separate and unchanged"],
    ["Docs/", "Midterm document, its diagrams and AI-generated images, and the asset list (AssetList.md)"],
  ], [45, 55]),
  gap(),
  P("Naming: PascalCase for scripts and classes (GuardBrain.cs). Prefixes: PF_ prefabs, M_ materials, T_ textures, SC_ scenes, SO_ ScriptableObjects. AI-generated files end with _AI (T_Painting_LadyInGreen_AI.png)."),
  P("**Main scripts and how they connect**"),
  ...image("class_diagram.png", 640, 382, "Figure 5 – Main scripts and systems"),
  P("**External packages, APIs and keys.** The game uses no online API or AI service, so there are no API keys and no running costs. A .gitignore is still set up so that no local secrets or personal settings are ever committed. Every external or generated asset (Asset Store, Mixamo, sound banks, Suno, image model) gets a line with its source and license in Docs/AssetList.md."),

  H2("Production schedule"),
  table(["Week", "Course topic", "Milestone", "My tasks"], [
    ["9", "Break", "Optional: first playable core loop", "Repo, URP project and task board (done before the midterm) · player controller (walk, crouch, sprint, look) · greybox the museum with ProBuilder · bake the NavMesh"],
    ["10", "Embedding AI APIs into Games", "Core loop playable with placeholder art", "Steal interaction · GameManager (timer, win/lose) · NoiseSystem · one guard with Patrol and Chase · basic HUD"],
    ["11", "PCG and Generative AI", "In-game AI feature working", "Full FSM (4 states) · vision cone, hearing, suspicion meter · Search behaviour · 3 guards with GuardProfiles · debug gizmos"],
    ["12", "LLM-Powered NPCs and Game Characters", "Content complete, first playtest", "Asset Store art replaces greybox · Mixamo animations · AI-generated paintings and textures · Suno music, SFX · menus · first playtest with 3 people"],
    ["13", "Open-Source, Local AI and Workshop", "Feature freeze, polish, second playtest", "Baked lighting · Profiler performance pass · balance values from playtest notes · should-haves (coins, hiding, alerts, barks) · second playtest"],
    ["14", "Finalization", "Final build, delivery", "Bug fixes · optimisation · Windows build · final documents and prompt log"],
  ], [8, 24, 24, 44]),

  H2("Task split"),
  P("As a solo team I own every task. The 23 tasks from the schedule above are tracked on a GitHub Projects board with the columns Todo, In Progress and Done. Each card starts with its week (W9–W14). The board is private like the repository, so a screenshot is included."),
  P("**Board:** " + BOARD),
  ...image("task_board.png", 560, 374, "Figure 6 – GitHub Projects task board (top of the Todo column)"),

  H2("Risks"),
  table(["Risk", "Why it could happen", "What I will cut if it happens"], [
    ["1. 3D art and lighting take too long", "Solo team, realistic 3D, URP lighting needs tuning", "Keep the greybox look with simple materials in some rooms. Cut the museum from 7 to 5 rooms (merge Storage and Sculpture Corridor into the lobby). Use realtime lighting instead of baking."],
    ["2. Guard AI bugs (stuck guards, unfair detection)", "NavMesh and raycast edge cases are hard to predict", "Cut the alerting and escalation features. Go from 3 guards to 2. Spend that time on debugging and fair detection."],
    ["3. Workload from other courses / exams", "One person does everything", "Cut all should-haves in this order: coins → hiding spots → barks → rating. The must-have list stays the minimum for the final."],
  ], [26, 30, 44]),
];

// ---------------- document ----------------
const doc = new Document({
  creator: "Muhammed Can Ablay",
  title: "Rob Night – Midterm",
  styles: {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 34, bold: true, color: NAVY }, paragraph: { spacing: { before: 360, after: 160 }, keepNext: true, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 28, bold: true, color: "B7791F" }, paragraph: { spacing: { before: 300, after: 120 }, keepNext: true, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 23, bold: true, color: NAVY }, paragraph: { spacing: { before: 200, after: 80 }, keepNext: true, outlineLevel: 2 } },
    ],
  },
  numbering: { config: [{ reference: "bul", levels: [{ level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 270 } } } }] }] },
  sections: [{
    properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } } },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ text: "Castamere Games – Rob Night – Midterm   |   ", size: 16, color: "777777" }), new TextRun({ children: [PageNumber.CURRENT], size: 16, color: "777777" })] })] }) },
    children: [...cover, ...disclosure, ...gdd, ...aiPlan, ...tech],
  }],
});

const out = path.join(__dirname, "..", "CastamereGames_Midterm_GDD.docx");
Packer.toBuffer(doc).then((buf) => { fs.writeFileSync(out, buf); console.log("wrote", out); });
