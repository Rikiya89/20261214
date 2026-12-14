# FLORA — Phase Prompts v2

Setup:
1. Put `CLAUDE.md` in the Unity project root.
2. Put `SPEC.md` and this file in `Assets/Flora/Documentation/`.
3. Run the phases in order, in a fresh Claude Code session each, started in the project root.
4. Review each phase's report before starting the next one.

| Phase | Name | Depth | Who verifies |
|---|---|---|---|
| 0 | Inspect & architecture | DEEP (plan only) | Master reviews ARCHITECTURE.md |
| 1 | Harness, test signals, check suite | STANDARD | check script + Master |
| 2 | Audio foundation & signal bus | STANDARD | check script + listening test |
| 3 | Flower engine | LOOP | check script |
| 4 | Reactive shader system | DEEP | check script + visual review |
| 5 | World construction (run once per zone) | DEEP | check script + visual review |
| 6 | Inspector polish, presets, panel, sync | STANDARD | check script + ClientSim |
| 7 | Optimization & upload readiness | LOOP | check script, then Master in VRChat |

On Windows, replace `Tools/flora-check.sh` with `Tools/flora-check.ps1` everywhere below.

---

# Claude Code Prompt — DEEP

Run with: `/model opusplan` · plan at `/effort xhigh`

```text
# Task
Phase 0 — Inspect the Unity project and write ARCHITECTURE.md for FLORA. Planning only. Write no runtime code, shaders or scenes.

## Context
Read CLAUDE.md and Assets/Flora/Documentation/SPEC.md in full first.

## Requirements
1. Inspect and record:
   - Unity version
   - render pipeline
   - Packages/manifest.json and vpm-manifest.json
   - VRChat SDK, UdonSharp, AudioLink and ClientSim versions (or their absence)
   - existing scenes, shaders, scripts and assets
   - existing folder conventions
   - git status
   - which Unity automation is available here: Unity CLI, Unity MCP, batchmode executable path, OS
2. Inspect the installed AudioLink source (its cginc and Udon scripts) and record the exact data layout you will rely on:
   - 4-band rows and crossover settings
   - DFT spectrum row and its bin-to-frequency mapping
   - filtered values, chronotensity, any autocorrelator
   - the readback API for Udon, if one exists
   If AudioLink is not installed, note how to install it via VCC/vpm and read the docs in its repository instead.
3. Verify the UdonSharp constraints listed in CLAUDE.md §2 against the installed version: custom class/struct serialization, enums, AudioClip[] fields, Material.SetFloat/SetFloatArray, Shader.SetGlobal*, Networking server time, VRCAsyncGPUReadback, PlayerData persistence, IEditorOnly. Mark each Confirmed / Not available / Unverified.
4. Write Assets/Flora/Documentation/ARCHITECTURE.md containing:
   - Environment table (versions, OS, Unity path, automation method)
   - Signal bus design: texture size and layout (which texel holds what), double-buffer state, how each of the 12 channels maps to AudioLink data, transient detection, adaptive normalization, idle blend, how channel settings reach the bus
   - FloraSignals.cginc API (function signatures)
   - Mapping-slot property naming scheme and the curve LUT layout
   - Global _Flora* properties: list, owner, update rule
   - Component list: name, Udon or editor-only, responsibility, Inspector fields
   - Sync model: synced variables, ownership, late-join, permission modes
   - Quality-tier matrix: exactly what Low/Medium/High change
   - CPU readback uses (ideally none), with justification
   - Check viewpoints: 6 named camera poses (spawn, garden, cathedral, core near, core far, silent bloom) used for budget checks
   - Acceptance checks per phase 2–7, each written so a C# editor script can verify it, naming the asset, component or metric it checks
   - Risks and deviations from SPEC, with the proposed substitute for each
5. Propose any change to CLAUDE.md §3 decisions as a clearly marked "Proposed deviation" section. Do not apply it.

## Constraints
- Change nothing in the project except: git init plus an initial commit of the untouched project (if no repo exists), creating Assets/Flora/Documentation/, and writing ARCHITECTURE.md and progress.md.
- Mark every API claim Confirmed (seen in installed source) or Unverified.

## Expected Result
ARCHITECTURE.md is complete enough that Phase 1 can write the entire check suite from it without guessing names. Stop after the phase report. Do not start Phase 1.
```

---

# Claude Code Prompt — STANDARD

Run with: `/model sonnet` · `/effort high`

```text
# Task
Phase 1 — Build the verification harness, test signals, folder structure and the full check suite for phases 2–7.

## Context
Read CLAUDE.md, SPEC.md and ARCHITECTURE.md. ARCHITECTURE.md defines all names. Use them exactly.

## Requirements
1. Create the SPEC folder structure under Assets/Flora/:
   Scenes, Scripts/Runtime, Scripts/Editor, Shaders/{Core,AudioReactive,Botanical,Environment}, Materials, Prefabs/{Flowers,Audio,Environment,Systems}, Meshes, Textures, Audio/TestSignals, Settings, Documentation, ThirdParty.
   Add the UdonSharp assembly setup that the installed version requires.
2. Install or confirm the packages through VCC/vpm: VRChat Worlds SDK, UdonSharp, AudioLink, ClientSim. Do not change the Unity version.
3. Generate CC0 test signals (WAV, 48 kHz, mono) into Assets/Flora/Audio/TestSignals/ with an editor script or offline script:
   - sweep_20_20k_20s
   - tones at 40, 120, 350, 1000, 3000, 6000 and 12000 Hz, 3 s each with 1 s of silence between
   - kick_120bpm: pitch-dropping sine bursts
   - snare_120bpm: noise plus 200 Hz tone, on beats 2 and 4
   - hihat_16ths: high-passed noise bursts
   - silence_10s
   - mix_loop_16s: all percussion layers plus a pad
   Note them in LICENSES.md.
4. Write Assets/Flora/Scripts/Editor/Checks/FloraCheck.cs:
   - Entry point: Flora.EditorTools.FloraCheck.Run, reading -floraPhase N.
   - Runs every check for phases ≤ N.
   - Prints one line per check: "FLORA PASS <id> <message>" or "FLORA FAIL <id> <message>".
   - Exits with code 1 if any check fails.
   - Always-on checks: compile errors = 0, Flora shader compile errors = 0, missing script references in Flora scenes and prefabs = 0.
   - Phase checks 2–7: implement every acceptance check from ARCHITECTURE.md now. They are expected to FAIL until their phase is built.
   - Budget checks render the 6 named viewpoints per quality tier and read UnityEditor.UnityStats (or an equivalent) for draw calls and triangles. Label the results editor-measured.
5. Write Tools/flora-check.sh and Tools/flora-check.ps1:
   - Run Unity in batchmode with -executeMethod, the phase argument, -logFile Logs/flora-check.log and -quit.
   - Echo the FLORA lines, then exit with Unity's exit code.
   - If the project is open in the Editor, print a clear message and exit 2.
6. Create the empty scenes Flora_World.unity and Flora_AudioTest.unity with the VRChat scene descriptor.

## Constraints
- Checks must test the real assets and metrics. No placeholder PASS lines.
- After this phase, FloraCheck is protected: later phases may add checks but must not weaken or remove any.

## Verification
- Run `Tools/flora-check.sh --phase 1`. It must exit 0.
- Run `--phase 7`. It must run to completion and show the expected FAIL lines. Paste both outputs.

## Expected Result
A trustworthy harness. Phase report, commit, stop.
```

---

# Claude Code Prompt — STANDARD

Run with: `/model sonnet` · `/effort high`

```text
# Task
Phase 2 — Audio foundation: drag-and-drop Audio Manager, AudioLink wiring, GPU signal bus, channel preview.

## Context
Read CLAUDE.md, SPEC.md §4–5, ARCHITECTURE.md (signal bus, components, AudioLink layout).

## Requirements
1. FloraAudioManager (UdonSharp):
   - Fields from SPEC §4, including a Tracks AudioClip[] playlist.
   - Plays through exactly one AudioSource, which is also the AudioLink source.
   - Editor-side validation auto-fills references.
   - Prefab at Prefabs/Audio/FloraAudioManager.prefab containing the AudioSource, VRC_SpatialAudioSource and the AudioLink instance.
2. Signal bus:
   - Shader Flora/Core/SignalBus, a double-buffered CRT asset and its material, built exactly to the ARCHITECTURE.md layout.
   - Implements all 12 channels with every per-channel control, transient cooldown/decay, adaptive normalization and idle blend.
3. Channel settings:
   - Editor-only authoring component plus custom Inspector, grouped per channel.
   - Writes settings to the bus material in edit mode. Applies on change with no Play Mode restart.
   - Response curves bake into the shared LUT texture.
4. FloraSignals.cginc with the API from ARCHITECTURE.md.
5. Flora_AudioTest scene:
   - The Audio Manager.
   - A channel preview: 12 labeled bars plus a scrolling history strip rendered by a debug shader sampling the bus.
   - A track list containing all test signals.

## Constraints
- No Udon per-frame Update except the player-position global, if it is introduced here.
- Silence must produce the idle animation, not zeros.

## Verification
1. Run `Tools/flora-check.sh --phase 2` and paste the output. It must exit 0.
2. If you can drive the Editor in Play Mode with audio running, record per-channel response for each test tone and percussion file into progress.md (a table of channel × signal, peak values). If you can't, say so.
3. Add a manual listening checklist for Master: each test tone lights its intended channel most; kick, snare and hi-hat fire their transient channels; silence goes idle within the configured time; swapping a clip in Play Mode works without errors.

## Expected Result
Dropping any clip into Tracks makes the preview react. Phase report, commit, stop.
```

---

# Claude Code Loop — LOOP

Run with: `/model sonnet` · `/effort medium` · auto mode

## Prerequisites (must exist before starting)
- [ ] Task source: SPEC.md §3 + ARCHITECTURE.md generator section
- [ ] Check command: `Tools/flora-check.sh --phase 3` (prints FLORA PASS/FAIL lines, exits non-zero on failure)
- [ ] Protected paths: `Tools/`, `Assets/Flora/Scripts/Editor/Checks/`, `CLAUDE.md`, `SPEC.md`, `ARCHITECTURE.md`
- [ ] Phase 2 committed. Unity Editor closed during the run.

## Goal
```text
/goal All five flower families (Phyllotaxis, Rose, Superformula, LogSpiral, Recursive) have editor generators with Generate/Regenerate/Bake/Bake LODs, deterministic output per seed, padded bounds, UV0–UV2 per SPEC §3, tier vertex counts within budget, baked mesh assets and prefabs — proven by `Tools/flora-check.sh --phase 3` exiting 0 with its FLORA PASS lines shown; no edits to protected paths and no change to phase 1–2 behavior; or stop after 30 turns and record what remains in Assets/Flora/Documentation/progress.md.
```

## Kickoff context
```text
# Task
Phase 3 — Mathematical flower engine. Read CLAUDE.md, SPEC.md §3, ARCHITECTURE.md.

## Requirements
- One editor generator per family, sharing a common base for mesh assembly, bounds padding, barycentric UV1, UV2 phase data and the LOD chain.
- A Flower Generator component (editor-only authoring) with a custom Inspector, grouped headers, tooltips and ranges.
- Guard against non-finite values; Recursive depth is capped at 7.
- Bake to Assets/Flora/Meshes/ and Prefabs/Flowers/ (one prefab per family, using a temporary Flora/Botanical/Petal placeholder material if Phase 4 isn't done).
- No runtime mesh generation.

## Working method
One family per iteration: implement → run the check → fix. Commit after each family passes.
```

---

# Claude Code Prompt — DEEP

Run with: `/model opusplan` · plan at `/effort xhigh`

```text
# Task
Phase 4 — Audio-reactive shader system.

## Context
Read CLAUDE.md, SPEC.md §6 and §9, ARCHITECTURE.md (mapping slots, globals, LUT). Phase 3 prefabs exist.

## Requirements
1. Implement Flora/Botanical/Petal, Stem, Wire; Flora/Environment/Floor, Ring, Shockwave; Flora/Particles/Mote. All shaders:
   - Sample only FloraSignals.cginc.
   - Implement 4 mapping slots and only the destinations that make sense for that shader.
   - Use UV2 for spatial phase offsets.
   - Respect _FloraReduceMotion, _FloraGlobalIntensity, the zone intensity and the comfort caps (CLAUDE.md §5).
2. Custom Material Inspector, shared by all Flora shaders:
   - Grouped sections; mapping slots show the channel name and a destination popup.
   - Hides unimplemented destinations.
   - Includes a "Bake curve to LUT" action.
3. Wireframe uses the UV1 barycentrics. Translucency uses alpha-to-coverage or dither by default, with an optional blended mode counted against the layer budget.
4. Kick shockwave: radial propagation from a world-space origin property, rate-limited by the bus cooldown.
5. Particles: shader-driven size, brightness and alpha from the bus. Emission rate stays constant unless ARCHITECTURE.md justifies readback.
6. Assign materials to the Phase 3 prefabs and build a shader showcase in Flora_AudioTest.

## Constraints
- Stereo macros everywhere; constant loop bounds; no geometry shaders; no full-screen passes.
- A flash-rate limiter in the bus or the shader keeps luminance flashes at 3 Hz or less.

## Verification
1. Run `Tools/flora-check.sh --phase 4` and paste the output (exit 0 required).
2. Capture editor screenshots of the showcase under silence, bass tone, hi-hat and mix_loop, and save them to Documentation/screenshots/phase4/.
3. Add a manual visual checklist for Master, including a headset check of both eyes.

## Expected Result
Every flower reacts through its mapping slots without code edits. Phase report, commit, stop.
```

---

# Claude Code Prompt — DEEP

Run with: `/model opusplan` · plan at `/effort xhigh`

Run this phase once per zone, in the order D → A → B → C → E (the centerpiece first). Replace `<ZONE>` each time.

```text
# Task
Phase 5 — Build <ZONE> in Flora_World.unity.

## Context
Read CLAUDE.md, SPEC.md §2, §7, §11, ARCHITECTURE.md (viewpoints, quality matrix), and progress.md (zones already built). Reuse existing prefabs and materials. Make zone material variants rather than new shaders.

## Requirements
1. Build <ZONE> exactly as SPEC §7 describes, using the art direction in CLAUDE.md §6. Composition comes first: negative space, a clear focal point and sightlines toward the Resonance Core.
2. Walkable floors with colliders, boundary colliders, a path to the neighboring zones at comfortable gradients, and no reachable void.
3. Zone root with a Zone Intensity value applied to its material variants.
4. If <ZONE> is A: spawn point, respawn height, and the proximity unfolding driven by _FloraLocalPlayerPos.
   If <ZONE> is D: the main AudioSource placement and the full centerpiece list from SPEC §7.
5. Environment Controller fields (SPEC §8) for this zone, with placement regenerated in edit mode only.
6. Static flags, LODGroups and GPU instancing on shared materials.

## Verification
1. Run `Tools/flora-check.sh --phase 5` and paste the output. Zone checks for zones not built yet may FAIL; list them. Every check for <ZONE> and every budget check at this zone's viewpoints must PASS.
2. Save screenshots from this zone's viewpoints (High and Low) to Documentation/screenshots/phase5/<ZONE>/.
3. Manual checklist for Master: walk the path in desktop and VR, check scale feeling and comfort.

## Expected Result
<ZONE> is complete and within budget. Phase report, commit, stop.
```

---

# Claude Code Prompt — STANDARD

Run with: `/model sonnet` · `/effort high`

```text
# Task
Phase 6 — Inspector polish, presets, in-world panel, synchronization, comfort controls.

## Context
Read CLAUDE.md, SPEC.md §8, §10, §11, ARCHITECTURE.md (components, sync model, quality matrix).

## Requirements
1. World Manager (SPEC §8): its fields drive _Flora* globals, the post-processing volume and particle toggles. Apply on change.
2. Presets as editor-only ScriptableObjects:
   - Quality Low/Medium/High
   - Channel Profiles: Ambient, Techno, Orchestral
   - Material Looks
   Each has an Apply button. Quality presets must also switch at runtime through the panel (local).
3. In-world panel (UdonSharp, uGUI or mesh buttons, monochrome) with the SPEC §10 controls, the permission modes, a Lock toggle, and the synced versus local split.
4. Sync per SPEC §10:
   - owner-authoritative manual sync
   - server-time start
   - late-join seek
   - drift correction when drift exceeds a threshold (default 0.5 s, Inspector-exposed)
   - ownership handover
   - missing-clip skip
5. Comfort: Reduce Motion and Disable Strong Transients (local). Optionally persist them with PlayerData if Phase 0 confirmed it is available.
6. Inspector pass across all Flora components: headers, tooltips, ranges, defaults; no raw unnamed fields.

## Verification
1. Run `Tools/flora-check.sh --phase 6` and paste the output (exit 0).
2. ClientSim: test play/pause/next, a simulated late join (if supported) and the Reduce Motion toggle. Report exactly which parts ClientSim could and could not simulate.
3. Manual checklist for Master: a multi-client sync test in VRChat (Build & Test with two clients), and a permission-mode test.

## Expected Result
The world is fully controllable from the Inspector at edit time and from the panel at runtime. Phase report, commit, stop.
```

---

# Claude Code Loop — LOOP

Run with: `/model sonnet` · `/effort medium` · auto mode

## Prerequisites (must exist before starting)
- [ ] Task source: CLAUDE.md §4 budgets + ARCHITECTURE.md quality matrix and viewpoints
- [ ] Check command: `Tools/flora-check.sh --phase 7`
- [ ] Protected paths: `Tools/`, `Assets/Flora/Scripts/Editor/Checks/`, `CLAUDE.md`, `SPEC.md`
- [ ] Phases 0–6 committed. Unity Editor closed during the run.

## Goal
```text
/goal Every check through phase 7 passes, including draw-call, triangle, transparent-layer and particle budgets at all 6 viewpoints for Low, Medium and High, zero compile/shader/missing-reference errors, and README.md and LICENSES.md complete per SPEC §13 — proven by `Tools/flora-check.sh --phase 7` exiting 0 with its FLORA PASS lines shown; optimize only by reducing cost (LOD, culling groups, batching, instancing, particle caps, shader variants), never by removing SPEC features or editing protected paths; or stop after 40 turns and record what remains in Assets/Flora/Documentation/progress.md.
```

## Kickoff context
```text
# Task
Phase 7 — Optimization and upload readiness. Read CLAUDE.md, SPEC.md §11 and §13, ARCHITECTURE.md, and progress.md.

## Working method
1. Run the check. Pick the worst-failing budget. Profile it (Frame Debugger stats via the check viewpoints). Apply one optimization. Re-run. Commit when a budget flips to PASS.
2. When everything passes:
   - Write README.md (SPEC §13 sections).
   - Finalize LICENSES.md.
   - Write the "VRChat upload checklist" for Master: SDK Control Panel validation, Build & Test, headset check at each tier, upload size, music rights.
3. In progress.md, a final results table with three separate columns: editor-measured / manual-pending / VRChat-client (empty until Master fills it).

Do not upload or publish.
```
