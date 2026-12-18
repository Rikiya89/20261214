# FLORA: Harmonic Geometry — polish audit · 2026-12-18

## Summary and BASELINE_PHASE

**BASELINE_PHASE = NONE**. No phase has a verified pass. This checkout contains the VRChat authoring source, with no generated world to photograph. The most actionable risks are repeated onset gates, missing per-channel normalization, identical flower responses across zones, and a flash path that bypasses the intended comfort envelope. Prioritize the verification foundation and comfort gates ahead of aesthetic tuning.

### Audit checklist

- [x] Locate target, rules, project versions, Git state and phase evidence.
- [x] Check for an open target, harness and compatible editor. Attempt fallback compile.
- [x] Inspect bus binding and add editor-only capture code. Check C# against available references.
- [x] Audit audio, rendering, composition, runtime, Inspectors, budgets, comfort and assets from source. Run offline signal probes.
- [x] Rank fixes, define acceptance checks and independent batches, review procedural assets and decisions.
- [ ] **Blocked** — Unity 2022.3.22f1 import/compile and protected suite. Missing executable and suite.
- [ ] **Blocked** — 126 renders, live channel traces, per-view GPU metrics, stereo, walk and multi-client checks. Missing baked scenes, fixtures and target editor. Nothing here is editor-measured or VRChat-client verified.

### Inventory and checks

All paths relative to `FLORA-VRChat/` unless prefixed with ../. Parent `README-FLORA-Unity6.md:3` distinguishes its local Unity 6 experience. Its scenes and ../FLORA-Checks images are excluded. In the target, root CLAUDE.md and Documentation/{SPEC.md,ARCHITECTURE.md,PHASES.md,progress.md,LICENSES.md,README.md} are all absent. Applied ../Assets/Doc/{CLAUDE,SPEC,PHASES}.md and read target README.md plus Documentation/{Audio,Geometry,Verification,AssetInventory}.md. No alternative architecture, progress or license register found. No check edits, scene generation, downloads or publishing.

- Unity 2022.3.22f1 (887be4894c44), Built-in (`ProjectSettings/ProjectVersion.txt:1–2`, `GraphicsSettings.asset:41`). CLI inventory returned only 6000.6.0f1 and 6000.6.7f1. No project lock, Temp or Library in target. No target Editor to close.
- **Confirmed** installed package manifests and `Packages/vpm-manifest.json:1–28` agree on VRChat Base and Worlds 3.10.7 and AudioLink 3.1.2. **Confirmed** UdonSharp and ClientSim are present in `Packages/com.vrchat.worlds/Integrations/` under Worlds 3.10.7. Independent version numbers **Unverified**. No separate package versions in lock. ClientSim/Runtime/Utilities/ClientSimResourceLoader.cs:9–24 looks for a separate package path.
- **Confirmed** from installed com.llealloo.audiolink/Runtime source — Scripts/AudioLink.cs:31 exposes audioSource, Shaders/AudioLink.cginc:5–7,41–55 places DFT at (0,4) and four bands at (0,0), 24 bins/octave from 13.75 Hz. Shaders/AudioLink.shader:164–212,250–274,305–341 shows G is filtered EQ magnitude, optional upstream autogain and four-band shaping. AudioLink.prefab:61–75 enables autogain. **Unverified** for every other SDK or AudioLink API interaction below, including proxy serialization, defines after import, callbacks, timing, ownership, descriptor, UI and stereo behavior. FLORA call sites only establish intent.
- Git initially clean, main, non-shallow. Last 15 requested, one available via `git log -15` — `5236b6a 2026-12-14 Update the project`. Local installed VPM directories are outside tracked source. No baseline commit created.
- `Tools/flora-check.sh --phase 7` unavailable. Neither platform wrapper nor FloraCheck.cs exists. Geometry and audio menu validators are separate. **FAIL lines: none emitted**. No PASS lines either. Fallback from target root, shell exit 127 before Unity launched:

```text
/Applications/Unity/Hub/Editor/2022.3.22f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD" -logFile /private/tmp/flora-202212-compile.log
zsh:1: no such file or directory: /Applications/Unity/Hub/Editor/2022.3.22f1/Unity.app/Contents/MacOS/Unity
```

### Capture contract

`Assets/Flora/Scripts/Editor/Capture/FloraPolishCapture.cs` exposes Tools → FLORA → Capture polish baseline and batch entry `Flora.EditorTools.FloraPolishCapture.Run` (graphics required). Roslyn C# 9 compiled this file alone against available Unity 6000.6.7f1 reference DLLs, without opening the project. Target compile and images remain unverified. Output `Assets/Flora/Documentation/screenshots/polish/baseline/` is empty, **0/126**. Running W:102–123 would create scenes, meshes, prefabs and materials, outside this audit.

Poses inferred from ../Assets/Doc/PHASES.md:62 and W:340–397,422–428. All root-local x=0, eye y=1.6, FOV 72° at builder defaults. See viewpoint table for z and aim. Preview scene, temporary material copies, point-filtered linear 12×1 texture instead of the CRT on each material (A:97–109, S:28–35). No bus change needed. Low/Medium/High × six views × idle, bass-hold, kick-000/150/400, hi-hat, full-mix at 1920×1080. Kick R7 = 1/.42/.10, illustrative exponential decay from peak. These are fixed post-envelope snapshots. They cannot demonstrate real travel, timing, luminance safety or upstream analysis. Shader _Time remains editor-driven. Particle simulation uses fixed seeds. Compare matched states and use timed sequences for temporal findings.

## Phase status table

Evidence key under Assets/Flora. W = Scripts/Editor/FloraWorldBuilder.cs, A = FloraAudioSetup.cs, P = FloraChannelProfile.cs, G = FloraGeometry.cs, I = FloraSurfaceInspector.cs, R = FloraWorldRecipe.cs in the same directory. M = Scripts/Runtime/FloraAudioManager.cs. E = Shaders/Core/FloraEnvelope.shader, S = Shaders/Core/FloraSurface.cginc, B = Shaders/Botanical/FloraBotanical.shader, N = Shaders/Environment/FloraEnvironment.shader. D = Documentation.

|Phase|Actual state|Source and remaining gate|
|---|---|---|
|0 Architecture|Incomplete|D/Verification.md:9–15, no ARCHITECTURE.md or approved poses, APIs and check IDs|
|1 Harness|Incomplete|FloraGeometryChecks.cs:10–50 and A:121–145 only. No phase runner or Audio/TestSignals suite|
|2 Audio|Partial|A:35–114, E:38–77, P:30–61. Double buffer and meter code, no baked bus, manager prefab, curve LUT, history or test scene|
|3 Flowers|Partial|G:118–138, W:178–203. Five generators, padded bounds, no baked prefabs, LOD chain or specified streams|
|4 Shaders|Partial|B/N:28–50, S:47–177. Two shared surface shaders, no barycentric wire, shared FloraSignals include or timed shock front|
|5 World|Source only|W:340–400 lays out five zones. No Scenes/Flora_World.unity, generated assets, walk or captures|
|6 Controls|Partial|M:90–233, W:491–520. Transport and local controls written, lock, permission presets and handover tests missing|
|7 Readiness|Unverified|D/Verification.md:9–15. No budget report, build, license ledger or upload evidence|

## Top 10 changes, ranked by visible impact ÷ effort

Judgment estimates on a 10-point impact scale, S=1, M=2, L=4. Rankings cover perceptible polish only. P0 safety and baseline gates take precedence. Acceptance references are proposed test IDs defined below, never existing PASS claims.

|Rank|ID|Change|Impact / effort|Score|Acceptance|Status|
|---:|---|---|---|---:|---|---|
|1|A01|Give Garden Bass expansion, Cathedral Mid curvature with soft Snare detail, Core Kick authority. Retain Seed proximity and E gain .3 without hits.|5 / S|5.00|CHK-ZONE|PROPOSED|
|2|C02|Reduce secondary ring emission and stagger existing radii to separate the inner form and preserve black gaps.|4.8 / S|4.80|CHK-CORE|PROPOSED|
|3|A02|Add bounded per-channel running peak and adjustable adaptation with a silence floor. Bake shared response curves separately from parameter texture.|9.4 / M|4.70|CHK-GAIN|PROPOSED|
|4|A05|Drive a single eased radial front from Core-local origin transformed to world space. Carry elapsed time on GPU, fade before E.|9.2 / M|4.60|CHK-WAVE|PROPOSED|
|5|H01|Add a shared limiter for visible transient luminance, ≥334 ms spacing and ≥80 ms easing across all routes. Keep continuous response independent.|9 / M|4.50|CHK-FLASH|PROPOSED|
|6|A03|Use rising-edge re-arm, multi-band positive flux and adaptive threshold. Separate beat confidence from flash eligibility.|8.8 / M|4.40|CHK-BEAT|PROPOSED|
|7|S03|Safe normalize with epsilon fallback, filter grazing highlights by normal derivatives.|4.3 / S|4.30|CHK-SHINE|PROPOSED|
|8|A04|Weight neighboring bins and require transient spectral dominance. Retain constant loop bounds, show realistic Treble limit.|8.4 / M|4.20|CHK-ISO|PROPOSED|
|9|H04|Show tier, motion and transient state. Increase small text and test 1.34 m console height for reach.|4 / S|4.00|CHK-UI|PROPOSED|
|10|C01|Retune gaps and inlay brightness to reveal Seed, Garden and Cathedral at approach, keep center empty.|3.9 / S|3.90|CHK-ARRIVE|PROPOSED|

## Full findings table

A = audio, H = comfort, S = shading, C = composition, D = runtime, I = Inspector/editor, P = performance, L = assets/docs, F = foundation. P0 broken or at risk, P1 likely visible cost, P2 refinement. Visual predictions await captures.

|ID|Severity|Evidence and finding|Proposed fix|Effort|Risk|Acceptance criterion|Status|
|---|---|---|---|---|---|---|---|
|F01|P0|D/Verification.md:9–15, fallback exit 127. No trusted run.|Recover the matching editor, original architecture, suite and fixtures. If unavailable, reconstruct gates from PHASES before baking in an isolated branch.|L|False baseline|CHK-BASE: pinned compile exits 0, protected suite runs through 7 and reports every failure, archive 126 valid frames before tuning.|BLOCKED: needs Unity 2022.3.22f1 and the protected Checks/ suite and Tools/flora-check.sh, none present and all off-limits to edit|
|A01|P1|W:160–170, B:28–35, A:100–105. Garden, Cathedral and Core reuse satin and the same flower routes. Snare has no default consumer.|Give Garden Bass expansion, Cathedral Mid curvature with soft Snare detail, Core Kick authority. Retain Seed proximity and E gain .3 without hits.|S|Loss of cohesion|CHK-ZONE: isolated stem deltas favor intended zone, compare garden, cathedral and core-far bass-hold/full-mix and silent-bloom kick-000.|PROPOSED|
|A02|P1|E:52–59, P:10–24. Static gain and power only. Quiet mix loses all onsets.|Add bounded per-channel running peak and adjustable adaptation with a silence floor. Bake shared response curves separately from parameter texture.|M|Noise pumping|CHK-GAIN: repeat quiet/limited test with autogain logged, Bass peak ratio ≤2, steady silence zero, <5% mix frames near ceiling.|PROPOSED|
|A03|P1|E:52–67. Single weighted onset retriggers even on held input. See Beat probes.|Use rising-edge re-arm, multi-band positive flux and adaptive threshold. Separate beat confidence from flash eligibility.|M|Missed soft beats|CHK-BEAT: 32-beat mix_loop_16s and limited copy each ≥30 matched, ≤1 extra, ±7 frames at 90 Hz, held step ≤1.|PROPOSED|
|A04|P1|E:24–36, P:32–44. Sparse samples and overlapping ranges. Kick→Snare .184, Snare→Hat .656.|Weight neighboring bins and require transient spectral dominance. Retain constant loop bounds, show realistic Treble limit.|M|Cost, muted accents|CHK-ISO: each isolated drum peaks highest on its own onset, other onsets <50% of it, seven tones retain dominant band.|PROPOSED|
|A05|P1|S:60–68,135–141, W:246,301,372. Floor origin z=−6+58=52 matches Core but Kick brightens pre-existing circles together. No hit age.|Drive a single eased radial front from Core-local origin transformed to world space. Carry elapsed time on GPU, fade before E.|M|Overlapping waves|CHK-WAVE: core-near and core-far timed kick-000/150/400 show increasing radius, no instant deck pulse, Low and reduced off. Use live replay too.|PROPOSED|
|A06|P1|E:74–77, S:59–68,168–175, M:28–30. Time-driven idle exists, no timed idle blend. Zero speed freezes and zero brightness blacks surfaces.|Crossfade into low-amplitude procedural idle on sustained silence or missing bus. Guard automatic defaults and preserve intentional user dimming.|M|Idle overpowers quiet music|CHK-IDLE: spawn and silent-bloom full-mix→idle for 10 s, no abrupt cutoff, moving nonblack default, repeat unplugged.|PROPOSED|
|H01|P0|P:41–42, E:61–76, S:98,141,171. Gates as close as 65/165 ms and 22 ms modeled rise.|Add a shared limiter for visible transient luminance, ≥334 ms spacing and ≥80 ms easing across all routes. Keep continuous response independent.|M|Softened impact|CHK-FLASH: analyze rolling 1 s luminance sequences at all views with adversarial alternating hits and max controls, ≤3 flashes, no full-field event, ≥80 ms easing.|PROPOSED|
|H02|P0|M:218–229, S:33–35,79–89,95–98,137–168. Reduced .14 scales many motions, disables waves and particles. Remapped hits, proximity scale and time-varying rotation lack independent caps.|Gate all transient slots for reduced/disable-strong modes. Bound proximity delta, angular velocity and displacement including frequency changes. Keep local.|M|Lost proximity cue|CHK-RM: compare identical head paths and 12 isolated slots at all tiers. No bursts, rotation ≤25%, displacement ≤50%, no forced camera motion.|PROPOSED|
|H03|P0|W:301–312,422–425. Deck spans z −6 to 82. Side kerbs only .17 m high, ends open.|Add invisible perimeter and end colliders, preserve return path and spawn.|S|Trapped visitor|CHK-WALK: traverse both edges and ends, jump and respawn at min/max scale without reachable void.|PROPOSED|
|H04|P1|W:451–452,491–520. Labels 17/21 px at .00155 m/px, nominal 26/33 mm. White on #2A2A2A normal and #6B6B6B pressed. No active values.|Show tier, motion and transient state. Increase small text and test 1.34 m console height for reach.|S|Panel clutter|CHK-UI: spawn and silent-bloom idle/full-mix, read all states and hit all targets seated/standing at 1–2 m in both eyes.|PROPOSED|
|S01|P0|B/N:39–41, A:107–109. Double-sided source alpha and depth off except deck. Nested shells risk wrong sort and excess overdraw.|Use coverage with MSAA and stable opaque dither fallback. Keep sparse motes blended. Test thickness on moving edges.|L|Grain and lost translucency|CHK-ALPHA: depth complexity at six poses ≤1/2/3 blended layers L/M/H, 0× and 4× MSAA orbit has no sort inversion.|PROPOSED|
|S02|P1|G:134–138, S:118–122,164–167. fwidth exists for UV stripes. No UV1 barycentrics or UV2 phase.|Bake specified streams and LODs, migrate phase reads atomically. Fade subpixel lines, retain padded bounds.|L|Vertex inflation|CHK-WIRE: five deterministic family meshes, required streams and bounds, core-far/cathedral idle slow pan without line crawl or budget regression.|PROPOSED|
|S03|P1|S:66,158–165. Zero half-vector possible, exponent up to 76, no footprint filtering for specular/fresnel.|Safe normalize with epsilon fallback, filter grazing highlights by normal derivatives.|S|Flat silver|CHK-SHINE: zero and opposing vectors finite, core-near full-mix stereo orbit retains edges without alternating eye sparkle.|PROPOSED|
|S04|P2|S:135–142,175–177, W:314–317,427–428. Shared fog, no explicit dark dither, bloom threshold, halo or tone mapping configured.|Match inlay and petal fog, test subtle stable monochrome dither. Tune existing emission rolloff first. Only evaluate supported reference-camera bloom after measuring clipping.|M|Black lift, extra GPU cost|CHK-GRADE: garden idle and core-far full-mix ramps preserve #050505 background and separable rings. Log threshold/halo width or bloom off.|PROPOSED|
|S05|P0|S:16–26,50–52,79,126. Surface stereo macros present, fallback uses per-eye camera until observer arrives. E:14–17 and FloraMeter.shader:9–12 use utility vertices.|Use stable neutral seed pose before local head. Verify stereo macros for each pass and document utility-pass conformance without changing CRT addressing.|M|Mirror inconsistency|CHK-EYES: identical seed geometry on first frame, both eyes and mirror, meter and 12 CRT cells valid.|PROPOSED|
|S06|P2|B/N:45–50 and S:37–42. Two near-identical programs, duplicated signal logic relative to required shared interface. No obvious globally unused surface property, mode-dependent no-ops.|Centralize sampling in FloraSignals.cginc. Record variants before stripping. Keep stereo, fog and instancing paths.|M|Missing platform variant|CHK-VAR: log imported and retained variants, all modes render. Source estimate 2×4 fog×2 instancing + 2 utilities = 18 before platform expansion.|PROPOSED|
|C01|P1|W:308–312,340–369. Threshold z −3/14/31/48/65 does not follow all zone arrivals. Parallel path lines compete with Seed.|Retune gaps and inlay brightness to reveal Seed, Garden and Cathedral at approach, keep center empty.|S|Weak wayfinding|CHK-ARRIVE: spawn→garden→cathedral idle and bass-hold walk shows one focal silhouette per arrival and a clear Core axis.|PROPOSED|
|C02|P1|W:372–389. Three nested sculptures, six default ring pairs and up to twelve satellites.|Reduce secondary ring emission and stagger existing radii to separate the inner form and preserve black gaps.|S|Loss of scale|CHK-CORE: core-near and core-far idle/full-mix show distinct inner, middle and outer silhouettes at every tier.|PROPOSED|
|C03|P2|W:356,389–399, M:219. No Low dust, only quiet roses and static inlays beyond Core.|Use subtle phase drift on existing distant petals. Maintain quiet return rhythm without adding geometry.|S|Distracting rest zone|CHK-FAR: Low cathedral and silent-bloom idle 10 s show background motion without bursts, compare reverse walk.|PROPOSED|
|D01|P0|M:112–162,185–200. Deserialization forces seek, ready handover lacks immediate recheck, missing active clip stops silently. Drift .28 s hard-coded.|Reconcile on handover, owner skips invalid tracks with warning and publishes one epoch, expose drift default .5 s. Guard empty source and playlist.|M|Desync or seek loop|CHK-SYNC: two clients, late join, paused join, owner exit, null middle/final/all clips and missing source, converge within threshold or idle safely.|PROPOSED|
|D02|P0|M:112–121,164–183,213–230. No explicit Update allocations or GetComponent loops. Rewrites seed materials every 75 ms, targets on change, transport polled each second.|Cache last head change, use approved minimal globals after API validation, avoid redundant transport setters and material writes.|M|Stale head position|CHK-CPU: measured 60 s steady run 0 B/frame attributed to manager, no unchanged writes or lost refresh on tier change.|PROPOSED|
|D03|P1|M:112–117,185–200, W:502–519. TakeControl lacks permission modes and lock.|Add Anyone default, instance owner and allow-list options with owner lock. Preserve local controls.|M|Ownership races|CHK-LOCK: denied peer cannot change transport while locked, personal controls unaffected before and after handover.|PROPOSED|
|I01|P1|R:12–35, P:9–28, M:10–40, I:7–46. Partial headers/ranges, sparse tooltips, Waves naming and no profile/look Apply.|Complete units, applicable ranges and warnings on all fields. Unify labels, add reset and Apply for quality, channel and look presets.|M|Unintended overwrite|CHK-UX: audit every field, invalid ranges warn, apply twice idempotent, reset restores documented defaults, local settings survive.|PROPOSED|
|I02|P1|G:46–65, P:47–61, A:87–114, W:262–279. Dirty and prefab recording present, existing mesh copied without Undo, profile silently returns on invalid input.|Group Undo for rebakes and affected settings, validate destinations with path-specific messages, preserve overrides and deterministic seed.|M|Stale serialized data|CHK-BAKE: two seed-144 bakes match geometry, Undo restores mesh GUID and data, reopen preserves overrides, invalid profile fails clearly.|PROPOSED|
|P01|P0|W:318–320, R:19. One directional light at .32, no justification. S:161 uses hard-coded light direction.|Remove generated key after checking panel and non-FLORA surfaces.|S|Dark ancillary UI|CHK-LIGHT: zero realtime lights all tiers, spawn and core-near idle unchanged.|PROPOSED|
|P02|P0|W:145,200–213,274–279,402–416. Instancing requested, no static batching evidence or distance LOD. No view statistics.|Measure actual batches and overdraw, instance repeated meshes where effective, batch stationary opaque trim only, cull by distance and cap motes by tier.|L|Lost pivots, popping|CHK-BUDGET: record 18 view/tier rows with Frame Debugger batches, texture residency, calls, triangles, layers, particles and ≤11.11 ms on named GPU. Built bundle ≤200 MB.|PROPOSED|
|L01|P0|README.md:3–15, D/AssetInventory.md:5–10, A:147–179. Staging instructions understate local packages, no rights ledger or generated test media.|Document actual root, regeneration, test matrix, demo provenance, dependencies and public-world rights per item. Keep unverified media excluded.|S|Misleading clearance|CHK-DOC: fresh checkout instructions match paths, all included dependencies and clips have source, license and public-use decision before release.|PROPOSED|

## Measurement notes

### Audio · offline numerical probes only

Missing phase-1 files preclude a literal mix_loop_16s result. In-memory 48 kHz mono reconstruction at 90 Hz, float64, using the installed triangular DFT and four-band formulas above with fixed input gain, no autogain, no texture quantization, scheduling, playback or client latency. Applied E:23–77 with P:9–44 defaults. Tests follow ../Assets/Doc/PHASES.md:93–101. Numbers characterize the math under stated inputs, not a live analyzer. No fixture files were added.

16 s mix at 120 BPM, kick .65 × sin(2π(48b+2.1(1−exp(−43b)))) × exp(−14b), b modulo .5 s. Snare (.35 noise + .2 sine at 200 Hz) decays at 31/s on beats 2 and 4. Hat .12 first-difference noise decays at 82/s every .125 s. Uniform ±1 NumPy default_rng(144) shared by snare and hat. Pad .12 sine at 220 Hz. Quiet = .05 mix, limited = .9 tanh(6 mix). Sweep .3 log sine 20 Hz–20 kHz over 20 s. Isolated tones .3 amplitude × 3 s from rest. Silence 10 s. Values rounded.

|Channel|Kick peak|Snare peak|Hat peak|Mix peak|Quiet|Limited|Sweep|Tone jitter σ max|Rise/tail ms|
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
|0 Sub Bass|.447|.018|0|.450|.018|.799|.704|.0006|156/556|
|1 Bass|.491|.258|0|.626|.039|.948|.832|.0012|156/556|
|2 Low Mid|.070|.091|0|.319|.002|.754|.948|.0004|156/556|
|3 Mid|.035|.171|.017|.177|.001|.424|.984|.0002|156/556|
|4 High Mid|.001|.242|.078|.262|.007|.379|.993|.0001|156/556|
|5 High|0|.308|.187|.349|.017|.506|.993|.0002|156/556|
|6 Treble|.029|.375|.251|.449|.029|.599|.993|.0008|156/556|
|7 Kick|.179|.100|0|.177|0|.665|.110|.0007|22/511|
|8 Snare|.184|.656|0|.657|0|.665|.330|.0009|22/511|
|9 Hi-Hat|0|.656|.769|.761|0|.812|.604|.0013|78/478|
|10 Volume|.047|.038|0|.078|0|.480|.266|.0005|156/556|
|11 Beat|.008|.115|0|.213|0|.518|0|.0002|22/433|

- Jitter = largest steady σ over last two seconds of any isolated tone. Separate unit energy step, 3 s on / 3 s off, measures first 90% of peak and first 10% after release (after maximum for onsets, includes re-gates). Continuous attack/release/smoothing 45/190/40 ms, transient 8/(35+115)/13 ms. Held step gated Kick, Snare and Beat twice and Hat four times. At 10 impulses/s, five Kick and ten Hat gates in one second. Actual luminance flashes unknown.
- Dominant means for 40/120/350/1000/3000/6000/12000 Hz were .695/.685/.929/.970/.993/.992/.989 on channels 0–6 respectively. Near-ceiling ≥.99 on ch4 and ch5 for 240 and 238 of 270 frames at 3 and 6 kHz. Zero ≥.99 frames on every channel for both mix and limited mix. All 12 respond somewhere. Kick excited Snare more than Kick. Snare excited Hat as strongly as Snare. Silence from rest all zero, mix tails below 1e−90 after 10 s. A .015 sine at 220 Hz peaked at .077 Bass, .019 Low Mid, zero elsewhere. Actual quiet ambient and mastered recordings remain untested.
- Beat gate within ±7 frames of a quarter note = on-grid. Mix 24 gates, 0 off-grid, 8 misses across 32 beats. Limited 54 gates, 22 off-grid. Quiet 0. These are onset events, not counted flashes. Upstream autogain may materially change these results. Rerun with real fixtures before committing thresholds.

### Composition and viewpoint budgets

Sightline hypotheses based on builder positions. Each view requires matched before/after pairs at idle and full-mix plus a continuous approach. Keep #050505, #111111, #333333, #AAAAAA and white. In each tier column U means unknown draw/triangle/alpha/frame-time headroom, no render available.

|View · eye z → aim (y,z)|Focal point, negative space, silhouette and depth check|Low|Medium|High|
|---|---|---|---|---|
|spawn −2.6 → 1.54,3|Seed stands on axis with four halos. Keep left console clear and test Core peek above unfolding silhouette (W:340–342,451).|U|U|U|
|garden 9 → 1.7,15|Stagger silver fans around clear center. Check dark spirals against fog, far arches behind Core axis (W:345–356).|U|U|U|
|cathedral 23 → 5,31|Six bays frame the high Core. Check repeated white uprights against dark branches and overlap of overhead rings (W:358–369).|U|U|U|
|core-near 45 → 7.4,52|Three nested forms and ring edges compete. Preserve a black gap around inner Fibonacci and inspect upward gaze (W:372–389).|U|U|U|
|core-far 36 → 7.4,52|Last bay in foreground. Keep suspended Rose legible through fog, retain separation from satellites at Low (W:359–389).|U|U|U|
|silent-bloom 65 → .9,72|Nine ash roses beyond empty center. Check silhouette against black, console and plinth clearance, Core behind on return (W:391–399,452).|U|U|U|

|Tier|Calls / triangles / blended layers caps|Estimated active procedural triangles|Particle cap used / budget (spare)|Realtime key vs target|
|---|---|---:|---|---|
|Low|150 / 500k / 1|133,824|0 / 3,000 (+3,000)|1 vs 0|
|Medium|250 / 1M / 2|232,944|405 / 8,000 (+7,595)|1 vs 0|
|High|400 / 2M / 3|269,472|405 / 20,000 (+19,595)|1 vs 0|

Estimates use D/Geometry.md:12–18 stand-in counts × W:340–399 tier loops plus 384 triangles per ribbon and 15,360 deck triangles (W:200–203). Excludes blocks, UI, particles, package objects, culling, stereo and extra passes. Not visible counts. Particle maximum = 3 × R:25 with M:218–219. Every view needs 90 fps (~11.11 ms) on a recorded reference GPU. No measured batching, texture residency or upload bundle. A:40–51 implies 768 B profile + 192 B double-buffered bus raw, excluding native overhead. A:147–179 demo WAV = 1,536,044 B. Approximate one-copy mesh payload ~2 MiB at 68 bytes/vertex and 16-bit indices for five defaults, grid and ribbon. Thus order 3–4 MiB raw generated core content before UI, packages, compression and serialization. Total upload size and margin against 200 MB unknown until built.


## Asset proposals table

Procedural or already-referenced resources cover the observed gaps. No third-party candidates proposed, so no external page, author or page license claims. No downloads. Size estimates are raw additions before import. No missing texture GUID can be diagnosed without baked materials. A procedural surface has no bitmap dependency by default.

|ID|Gap and evidence|Solution and monochrome treatment|Cost|Acceptance|Status|
|---|---|---|---|---|---|
|X1|Missing diagnostic WAV suite, ../Assets/Doc/PHASES.md:93–102|Synthesize the specified mono tones, logarithmic sweep, percussion, silence and mix. Original fixtures only, document rights before any CC0 declaration. Audio has no color.|96 kB/s PCM16 at 48 kHz, exclude fixtures from upload|CHK-BASE plus verify sample rates, durations and ledger|DONE: 7 WAVs, 48 kHz mono PCM16, deterministic regen verified, ledgered in LICENSES.md. CHK-BASE half (compile and suite) still BLOCKED by F01|
|X2|Flat dark trim and potential gradient steps, W:171–175, S:175–177|Use existing grayscale palette and procedural dither if ramps fail, no extra albedo or normal textures.|0 texture bytes, profile ALU|CHK-GRADE|PROPOSED|
|X3|Generic console and plain text controls, W:99–100,491–520|Retain LegacyRuntime.ttf after glyph check. Add geometric state marks using existing UI shapes in white and silver.|0 new font files, measure UI vertices|CHK-UI|PROPOSED|
|X4|No interaction sounds in W:502–520|Keep interactions quiet, use persistent visual feedback. Avoid contaminating analysis or adding playback sources.|0 audio bytes|CHK-UI and single-source validation|PROPOSED|
|X5|Procedural demo only, A:147–179|Keep First Light diagnostic until original or explicitly cleared exhibition music is selected. Preserve monochrome response and avoid artwork imports.|1.536 MB existing recipe, 0 extra|CHK-DOC and CHK-GAIN|PROPOSED|

For future external proposals restrict defaults to CC0 from Poly Haven, ambientCG, Kenney or CC0 Freesound, and SIL OFL fonts. CC-BY requires LICENSES.md attribution and an in-world credits line. Other sources/licenses require Master’s decision. No external exception requested.

## Decisions for Master

|ID|Decision and recommendation|Acceptance|Status|
|---|---|---|---|
|M1|Restore the authoritative VRChat project snapshot with baked world, architecture, fixtures and protected suite if available. Otherwise authorize a separate recovery phase on Unity 2022.3.22f1. Never substitute the parent Unity 6 world.|CHK-BASE|PROPOSED|
|M2|If architecture cannot be recovered, adopt the six provisional poses above or supply the original camera transforms before freezing comparisons.|CHK-BASE, 126 pose/state/tier PNGs|PROPOSED|
|M3|Choose reference PC GPU, headset, eye resolution and MSAA profile for the 90 fps gate. Keep editor and client data separate.|CHK-BUDGET|PROPOSED|

## Proposed deviation

None recommended. Existing gaps against CLAUDE.md §3 are findings, not approved exceptions. Keep double-buffered GPU processing, four routes, edit-time LUTs, static meshes, head-based proximity, one playback/analysis source and local visual controls. No new CPU readback, runtime transform animation or extra audio source.

## Execution batches

Each row is a separate future commit with at most five IDs. Acceptance inherits every criterion for the referenced IDs. Keep the protected suite intact, run all applicable checks after each commit and preserve baseline captures. Resolve M1–M3 before relying on comparisons. No polish work started.

|Batch|Items|Independent scope|Acceptance|Status|
|---|---|---|---|---|
|01|F01, X1|Restore verification prerequisites and freeze untouched baseline|CHK-BASE|PARTIAL: X1 DONE, F01 BLOCKED|
|02|H01, H02, H03, S05|Close exposure, motion, perimeter and observer risks|CHK-FLASH, CHK-RM, CHK-WALK, CHK-EYES|PROPOSED|
|03|A02, A03, A04|Calibrate signal processing independently of mappings|CHK-GAIN, CHK-BEAT, CHK-ISO|PROPOSED|
|04|A01, A05, A06|Author zone responses, wave travel and silence|CHK-ZONE, CHK-WAVE, CHK-IDLE|PROPOSED|
|05|D01, D02, D03|Stabilize transport and local state updates|CHK-SYNC, CHK-CPU, CHK-LOCK|PROPOSED|
|06|S02, S06, I02|Migrate mesh streams, shared shader interface and bake safety together|CHK-WIRE, CHK-VAR, CHK-BAKE|PROPOSED|
|07|S01, S03, S04, P01, X2|Resolve coverage, lighting and dark gradients|CHK-ALPHA, CHK-SHINE, CHK-GRADE, CHK-LIGHT|PROPOSED|
|08|C01, C02, C03|Tune promenade, center and resting zone|CHK-ARRIVE, CHK-CORE, CHK-FAR|PROPOSED|
|09|H04, I01, X3, X4|Finish panel feedback and Inspector workflow|CHK-UI, CHK-UX|PROPOSED|
|10|P02|Profile and optimize against the approved matrix|CHK-BUDGET|PROPOSED|
|11|L01, X5|Reconcile documentation, permissions and final readiness evidence|CHK-DOC, CHK-GAIN and phase 7 exit 0|PROPOSED|
