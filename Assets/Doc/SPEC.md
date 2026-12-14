# FLORA: Harmonic Geometry — Specification v2

Location: `Assets/Flora/Documentation/SPEC.md`. CLAUDE.md overrides this file on conflicts.

---

## 1. Objective

Build a walkable VRChat world that feels like entering a living mathematical garden. Sound controls the growth, movement, deformation and illumination of artificial botanical organisms.

Ingredients:
- mathematical flowers
- sacred geometry
- procedural botanical structures
- monochrome generative art
- real-time audio-reactive shaders
- immersive spatial composition

The result must be a working Unity scene ready for upload, not concept art or a proposal.

---

## 2. Art direction

**Monochromatic × Mathematical Botany × Sacred Geometry × Immersive Generative Art**

Palette and avoid-list: see CLAUDE.md §6. Every color is exposed in the Inspector.

Visual vocabulary:
- luminous mathematical flowers
- delicate geometric wireframes
- layered translucent petals (within the transparency budget)
- fine procedural particles
- concentric structures
- organic mathematical deformation
- controlled emission and bloom
- strong contrast and negative space
- a minimal dark environment

---

## 3. Mathematical flower system

Editor-time generators bake static meshes. All motion happens at runtime in shaders.

Shared generator outputs:
- mesh with padded bounds
- normals and tangents
- UV0 (petal-space parameterization)
- UV1 (barycentrics for wireframe)
- UV2 (x = petal index normalized, y = radial position, z = height, w = per-flower random), which gives shaders spatial phase offsets
- an optional LOD chain

Generation is deterministic for a given seed.

### A. Fibonacci phyllotaxis

    θ = n × π × (3 − √5)        (golden angle ≈ 137.508°)
    r = c × √n

Used to distribute petals, seeds, particles and geometric elements.

Exposed: element count, `c`, element scale falloff, vertical lift per index, element mesh.

### B. Rose curves

    r(θ) = a × cos(kθ)

Extruded into 3D petals.

Exposed: `k` (petal count and symmetry; rational `k = p/q` supported), radius `a`, thickness, curvature, height, twist.

### C. Gielis superformula

    r(φ) = ( |cos(mφ/4) / a|^n2 + |sin(mφ/4) / b|^n3 )^(−1/n1)

Used as an abstract silhouette and surface of revolution, optionally as a 3D product of two superformulas.

Exposed: `m`, `a`, `b`, `n1`, `n2`, `n3` (per axis in 3D mode), radial and vertical resolution.

Guard against division by zero and non-finite values.

### D. Logarithmic spirals

    r(θ) = a × exp(bθ)

Used for stems, vines, tendrils and expanding spatial structures, swept as tubes.

Exposed: `a`, `b`, turns, tube radius and taper, segments.

### E. Recursive botanical structures

Fractal branching. Exposed: depth (hard cap 7), branch angle, scale reduction, roll rotation, branches per node, seed.

Bake a single combined mesh, plus per-branch depth in a vertex attribute so shaders can drive growth.

### Common generator parameters (Flower Generator component)

Flower Type, Seed, Petal Count, Radial Resolution, Vertical Resolution, Flower Radius, Petal Width, Petal Length, Petal Thickness, Curvature, Twist, Symmetry, plus the family-specific coefficients above.

Buttons: **Generate**, **Regenerate (new seed)**, **Bake to Asset**, **Bake LODs**.

Vertex counts per quality tier must fit the CLAUDE.md §4 budgets.

---

## 4. Audio system — drag and drop

Workflow:
1. Import an audio file (MP3, WAV or OGG).
2. Select the `Flora Audio Manager`.
3. Drag the clip into the `Tracks` array.
4. Enter Play Mode.
5. The entire world reacts.

No code edits, shader rewiring or scene rebuilds are needed when the music changes.

Audio Manager Inspector:
- Tracks (AudioClip[]), Play On Start, Loop Track, Loop Playlist, Shuffle
- Master Volume, Playback Speed (pitch; document that this also changes pitch)
- Audio Sensitivity, Global Reaction Intensity
- AudioSource and AudioLink references (auto-filled and validated)
- Spatial settings via `VRC_SpatialAudioSource`: near, far, gain, 2D/3D blend

Rules:
- The same AudioSource is used for playback and for AudioLink analysis.
- Analysis must work in Unity Play Mode (ClientSim) and in the uploaded world.
- Note in the README that embedded clips increase upload size and require redistribution rights.
- Optional (Phase 6, only if time remains): a stream or video-player input feeding AudioLink. Document it, but do not make it a dependency.

---

## 5. Audio channels

Inspect the installed AudioLink:
- its 4-band layout and adjustable crossovers
- its DFT spectrum row
- its filtered/smoothed values, chronotensity and any autocorrelator

Record the exact data layout in ARCHITECTURE.md, then map the channels below onto it.

The Hz ranges are design targets, not guaranteed boundaries. Do not claim instrument separation from mixed audio.

| # | Channel | Type | Target | Primary use |
|---|---|---|---|---|
| 0 | Sub Bass | band | 20–60 Hz (best effort) | global expansion |
| 1 | Bass | band | 60–250 Hz | flower breathing |
| 2 | Low Mid | band | 250–500 Hz | stem deformation |
| 3 | Mid | band | 500–2 kHz | petal movement |
| 4 | High Mid | band | 2–4 kHz | geometric rotation |
| 5 | High | band | 4–8 kHz | fine surface animation |
| 6 | Treble | band | 8–20 kHz (best effort) | particles and highlights |
| 7 | Kick | transient | low-band energy rise | shockwaves |
| 8 | Snare | transient | mid-band energy rise | impulse animation |
| 9 | Hi-Hat | transient | high-band energy rise | particle and highlight bursts |
| 10 | Volume | aggregate | overall energy | global intensity |
| 11 | Beat | aggregate (approximate) | onset heuristic over summed band flux with adaptive threshold | coordinated animation |

Per-channel controls (all channels): Enable, Gain, Sensitivity, Threshold, Attack, Release, Smoothing, Min, Max, Response Intensity, Response Curve (baked to LUT), Frequency Range (where the data supports it), Invert.

Transient channels also get Cooldown and Decay.

Normalization:
- Use an adaptive running peak so that mastering loudness differences don't change reaction strength.
- Expose the adaptation speed.

Idle:
- When Volume stays under the threshold for an Inspector-set time, the bus blends to a slow procedural idle signal.

---

## 6. Reaction mapping

Each reactive material has up to 4 mapping slots (CLAUDE.md §3.3). A slot is: Enable, Channel, Destination, Multiplier, Offset, Min, Max.

Several slots may target the same destination; they add, then clamp.

Destinations:
- Object Scale (vertex scale about the pivot)
- Petal Expansion
- Petal Rotation
- Petal Curvature
- Flower Growth
- Vertex Displacement
- Wave Amplitude
- Wave Frequency
- Rotation Speed
- Emission Intensity
- Transparency
- Wireframe Intensity
- Particle Intensity
- Ring Expansion
- Shockwave Intensity

A shader only lists the destinations it implements. Its custom Material Inspector hides the rest.

---

## 7. World

The zones are connected by comfortable walking paths: gentle gradients, no stairs taller than VRChat step height, wide turns. Each zone root holds a Zone Intensity value (a material property on that zone's material variants) multiplied with the global intensity.

- **Zone A — The Seed.** A minimal entrance with a small luminous seed. It unfolds into sacred geometry as the local player approaches (driven by `_FloraLocalPlayerPos`). Spawn point is here.
- **Zone B — Fibonacci Garden.** Phyllotaxis flowers at several scales. Bass drives expansion; mid drives petal geometry.
- **Zone C — Harmonic Cathedral.** Monumental repeated botanical and mathematical architecture: symmetric patterns, luminous pillars, recursive branches, slow spatial transformation.
- **Zone D — The Resonance Core.** The centerpiece: an enormous suspended flower with concentric rings, floating petals, orbital particles, radial waveforms, fractal structures and shockwaves. The main AudioSource is placed here.
- **Zone E — Silent Bloom.** A calm resting area with small, slow flowers. Zone Intensity defaults to 0.3 and transients are off.

Required:
- spawn point(s)
- respawn height
- floor colliders on every walkable surface
- invisible boundary colliders
- no reachable void
- reference camera on the scene descriptor (holds post-processing)

---

## 8. Inspector controls

**World Manager:** Global Scale, Global Animation Speed, Global Audio Intensity, World Brightness, Background Color, Ambient Lighting, Visual Quality (default preset), Enable Particles, Enable Shockwaves, Enable Post-Processing.

**Flower Generator:** see §3.

**Flower Material** (custom Material Inspector): Base Color, Edge Color, Emission Color, Emission Intensity, Metallic, Roughness, Transparency, Fresnel Power, Wireframe Thickness, Surface Displacement, and Mapping Slots 1–4. Expose only what the shader implements.

**Audio Reaction:** per-channel settings from §5, and per-material slots from §6.

**Environment Controller:** Flower Density, Distribution Radius, Particle Density, Ring Count, Floor Wave Intensity, Environment Rotation, Fog Density, Lighting Intensity.
- Density and count changes regenerate placement in edit mode only.

**Presets:**
- Editor-only ScriptableObject assets for Quality (Low/Medium/High), Channel Profiles (e.g. "Ambient", "Techno", "Orchestral") and Material Looks.
- An **Apply** button writes them into materials and components.

Every Inspector field has a header group, a tooltip, a sensible default, and a range or slider where meaningful.

---

## 9. Shaders

Shared includes:
- `FloraCommon.cginc` — palette, stereo helpers, noise, easing
- `FloraSignals.cginc` — `FloraSignal(int ch)`, the mapping-slot evaluation, and globals

Shaders:
- `Flora/Core/SignalBus` (CRT)
- `Flora/Botanical/Petal`
- `Flora/Botanical/Stem`
- `Flora/Botanical/Wire`
- `Flora/Environment/Floor`
- `Flora/Environment/Ring`
- `Flora/Environment/Shockwave`
- `Flora/Particles/Mote`

Features across the set:
- procedural vertex displacement
- mathematical surface animation
- fresnel
- controlled emission
- baked-barycentric wireframe
- radial propagation waves
- procedural line patterns
- audio-reactive transparency
- spatial phase offsets from UV2

Requirements:
- correct in single-pass instanced stereo
- no full-screen custom passes
- material reuse with variants per zone

---

## 10. Interaction and synchronization

An in-world panel, minimal and monochrome, reachable from Zone A and Zone E. Controls:
- Play / Pause, Previous / Next (synced)
- Volume, Reaction Intensity, Quality, Reduce Motion, Disable Strong Transients (local)

Control permission:
- Configurable in the Inspector: Anyone / Instance owner / Allow-list of display names.
- Default: Anyone, with a "Lock" toggle that only the instance owner can set.

Sync:
- The owner holds synced `trackIndex`, `isPlaying`, `startServerTime` (server time) and `pausedAtSeconds`, using manual sync.
- Late joiners and all clients seek with `AudioSource.time = serverNow − startServerTime`, re-checked on deserialization.
- Ownership transfer must keep playback state.
- A missing clip skips to the next track and logs a warning.
- Visual reactions are computed locally from audio. Never sync audio or shader values per frame.

Optional: persist local comfort and quality settings with VRChat PlayerData, if available in the installed SDK.

Inspector authoring and the in-world panel are separate systems. Visitors cannot import local audio into a published world.

---

## 11. Performance and quality presets

Each preset controls:
- flower LOD level and visible flower groups
- particle max count and emission
- shader detail (a global float or keyword: wire on/off, displacement octaves)
- number of alpha-blended layers
- post-processing volume weight
- render distance, as distance-based visibility of object groups (the player camera's far clip is not controlled)

Use baked lighting where any lit surfaces exist; most of the world is emissive or unlit. Use static batching, GPU instancing on shared materials, mesh reuse and LODGroups.

Forbidden: per-frame mesh generation, per-frame allocations in Udon, per-frame Udon `Update` except the single player-position global.

---

## 12. Assets and licensing

Free assets only. Acceptable sources: VCC community packages (AudioLink, UdonSharp, ClientSim), Unity Asset Store free assets, appropriately licensed GitHub projects, CC0 assets, procedural generation.

Prefer procedural assets. Keep `LICENSES.md` complete, music included.

Test signals generated by the project are CC0 by construction.

---

## 13. Deliverables

- the world scene `Assets/Flora/Scenes/Flora_World.unity`
- the test scene `Assets/Flora/Scenes/Flora_AudioTest.unity`
- the five flower generators and baked prefabs
- the signal bus and all Flora shaders
- the drag-and-drop Audio Manager
- per-channel controls and mapping slots
- presets
- the in-world panel with sync
- quality and comfort controls
- `LICENSES.md`
- `README.md`
- `progress.md` with the verification log, separating editor-measured, manual-pending and VRChat-client results

README sections:
1. Change music
2. Generate and bake flowers
3. Adjust equations
4. Remap audio channels
5. Customize materials
6. Quality and comfort
7. Prepare for VRChat upload (manual steps)
8. Known limitations
