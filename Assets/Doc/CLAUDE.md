# FLORA: Harmonic Geometry — Project Rules for Claude Code

Place this file in the Unity project root (next to `Assets/`). Read it in full at the start of every session.

- Full spec: `Assets/Flora/Documentation/SPEC.md`
- Architecture (written in Phase 0): `Assets/Flora/Documentation/ARCHITECTURE.md`
- Progress log: `Assets/Flora/Documentation/progress.md`
- Phase prompts: `Assets/Flora/Documentation/PHASES.md`

Precedence: Master's explicit instructions → this file → ARCHITECTURE.md → SPEC.md.

---

## 1. What this is

A VRChat world: a monochrome mathematical garden where music, analyzed by AudioLink, drives the growth, deformation, motion and light of procedural botanical geometry.

Target PCVR and desktop first. Keep the architecture portable to a future Quest build.

Authoring is Inspector-first: every creative parameter must be editable in the Inspector or Material Inspector without editing source code.

---

## 2. Platform rules (hard)

- Use exactly the Unity version required by the installed VRChat Worlds SDK. Never upgrade or downgrade Unity.
- Use the Built-in Render Pipeline unless the installed SDK explicitly supports another. Never switch pipelines.
- Runtime logic is UdonSharp only. Forbidden at runtime: plain MonoBehaviours, compute shaders, VFX Graph, native plugins, external audio libraries.
- Editor-only C# (generators, custom Inspectors, bakers, validation) is allowed in `Assets/Flora/Scripts/Editor/`. Components that exist only for authoring must implement `VRC.SDKBase.IEditorOnly` (verify the interface exists in the installed SDK) so they are stripped from builds.
- Design around UdonSharp limits (verify against the installed version and record findings in ARCHITECTURE.md):
  - No serialized custom classes or structs.
  - Limited generics.
  - No runtime use of ScriptableObjects.
  - Use primitive arrays, Unity types, or one component per item instead.
- Install packages through VRChat Creator Companion or its CLI (`vpm` / `vrc-get`). Keep third-party code in its package folder or `Assets/Flora/ThirdParty/`.

---

## 3. Fixed architecture decisions

Do not change these unless you write the reason in ARCHITECTURE.md and flag it in your phase report.

1. **GPU signal bus.** Build a double-buffered Custom Render Texture (`Flora/Core/SignalBus`).
   - It reads AudioLink and outputs 12 processed channels.
   - Processing per channel: gain, sensitivity, threshold, attack, release, smoothing, min/max, response curve, invert, transient cooldown and decay, and idle blend.
   - Every Flora shader samples the bus through `FloraSignals.cginc`. Only the bus reads raw AudioLink.
2. **Edit-time authoring, runtime globals.**
   - Per-channel settings and per-material mappings are authored in the Inspector. Editor code writes them to materials and textures.
   - Udon touches only a small set of global shader properties (`_Flora*`) and playback state, and only when a value changes.
3. **Mapping slots.**
   - Each reactive material has up to 4 mapping slots: channel index, destination, multiplier, offset, min, max and enable.
   - An editor tool bakes response curves into one shared LUT texture.
4. **Motion on the GPU.**
   - Audio-driven scale, growth, displacement, rotation, emission and transparency run in shaders.
   - Never animate Transforms from audio.
   - Generated meshes get padded bounds so displacement never causes culling.
5. **CPU readback** is allowed only for values that need the CPU, such as particle emission rate.
   - Limit it to 10 Hz or less.
   - Use AudioLink's readback or VRChat's async GPU readback API (verify which exists in the installed versions).
   - List every use in ARCHITECTURE.md.
6. **One AudioSource** serves both playback and AudioLink analysis.
7. **Static topology.** Flower meshes are generated and baked in the editor and never rebuilt at runtime.
8. **Wireframes** use barycentric coordinates baked into a UV channel. No geometry shaders, because the Quest path must stay open.
9. **Translucency.**
   - Default to alpha-to-coverage (with MSAA) or dithered opaque with fresnel.
   - Use true alpha blending only within the transparent-layer budget below.
10. **Local vs synced state.**
    - Synced: play/pause, track index, start server time.
    - Local only: Reduce Motion, quality preset, personal volume, reaction intensity.
11. **Proximity effects** (such as Zone A unfolding) read a Udon-set global `_FloraLocalPlayerPos` (head position). Do not use the per-eye camera position, so both eyes, mirrors and cameras stay consistent.

---

## 4. Budgets (defaults, Master may edit)

| Metric | High | Medium | Low |
|---|---|---|---|
| Target frame rate (record reference GPU) | 90 fps | 90 fps | 90 fps |
| Draw calls at any check viewpoint | ≤ 400 | ≤ 250 | ≤ 150 |
| Visible triangles at any check viewpoint | ≤ 2.0 M | ≤ 1.0 M | ≤ 0.5 M |
| Overlapping alpha-blended layers | ≤ 3 | ≤ 2 | ≤ 1 |
| Live particles, world total | ≤ 20 k | ≤ 8 k | ≤ 3 k |
| Realtime lights | 0 unless justified in ARCHITECTURE.md | 0 | 0 |

- Upload size, audio included: 200 MB or less.
- Label numbers measured in the Unity Editor as **editor-measured**. Never present them as VRChat-client results.

---

## 5. Comfort (hard)

- No forced camera or player movement.
- No full-field flashes.
- No more than 3 luminance flashes per second (WCAG 2.3.1), even with Reduce Motion off.
- Ease emission changes over at least 80 ms.
- Reduce Motion is a local setting. When on, it:
  - disables shockwaves and transient bursts
  - caps rotation speeds at 25%
  - clamps displacement at 50%
- With silent or missing audio, show a graceful idle animation. The world must never freeze or go black.

---

## 6. Art direction (defaults, all Inspector-exposed)

- Palette:
  - `#050505` background
  - `#111111` secondary black
  - `#333333` dark gray
  - `#AAAAAA` silver
  - `#FFFFFF` white
- Strictly monochrome by default. Controlled bloom, strong contrast, generous negative space.
- Avoid: realistic botany, nightclub color, generic sci-fi decoration, clutter.
- The world should read as a contemporary digital-art exhibition, not a club.

---

## 7. Working rules

- **Git.**
  - If no repository exists, init one with a Unity `.gitignore` and commit the untouched project first.
  - Commit at the end of every phase as `flora: phase NN — <summary>`.
- **Scope.** Do not modify or delete anything outside these locations:
  - `Assets/Flora/`
  - `Tools/`
  - package additions in `Packages/manifest.json` / `vpm-manifest.json`
  - ProjectSettings changes the SDK requires (log every one in progress.md)
- **Check harness.**
  - `Tools/flora-check.sh` (macOS/Linux) or `Tools/flora-check.ps1` (Windows) is the source of truth for PASS/FAIL.
  - You may add checks. Never delete, weaken or skip an existing check without Master's approval in chat.
- **Batchmode.** Unity batchmode cannot open a project the Editor already has open. Before running the check script, make sure the Editor is closed, or drive the open Editor through the Unity CLI/MCP if one is installed.
- **Shaders.**
  - Every Flora shader uses `UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_VERTEX_OUTPUT_STEREO`, `UNITY_SETUP_INSTANCE_ID` and `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO`.
  - Every loop has a constant upper bound.
  - Expose only properties that the shader actually implements.
- **Free assets only.**
  - Record every external asset and every music file in `Assets/Flora/Documentation/LICENSES.md` with source URL, license, and whether it may be used in a public VRChat world.
  - If a license is unclear, do not use the asset; create a procedural replacement instead.
- Never upload or publish the world. Never claim VRChat-client or headset testing that you did not perform.
- If something in SPEC.md is infeasible in VRChat, implement the closest feasible version and report the deviation. Do not silently drop it.

---

## 8. Phase report (end of every phase)

Append to `progress.md`, then reply with:

1. **Implemented:** files created or changed
2. **Verified:** the command you ran and its PASS/FAIL lines (editor-measured)
3. **Manual checks for Master:** a checklist of what only a human, headset or VRChat client can verify
4. **Stubbed / unsupported / deviated:** each item with its reason
5. **Blockers for the next phase**
