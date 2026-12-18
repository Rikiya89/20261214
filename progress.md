# FLORA portfolio checklist

## Phase 0 · complete

- [x] Confirm root editor, package resolution, quality tiers and renderer features.
- [x] Identify the exhibition scene and trace input, analysis, shader routes and camera globals.
- [x] Inventory C#, shaders, includes, graphs and materials in [AUDIT.md](AUDIT.md).
- [x] Review compatibility, allocations, audio response, reference image, presentation and capture risks.
- [x] Document priorities, verification limits and the approval gate.

## Phase 1 · complete

- [x] Confirm and install Unity 6000.7.1f1 LTS (Apple silicon, editor only).
- [x] Migrate using Unity-generated files, update built-in packages and preserve the dependency list.
- [x] Resolve four editor lifecycle warnings, verify no obsolete API diagnostics and confirm Render Graph.
- [x] Render the exhibition camera and compile all 15 project shaders on Metal. Record 80 stage checks and 66 SRP compatibility results in [AUDIT.md](AUDIT.md).
- [x] Keep audio, scene authoring, shader polish and capture work outside Phase 1.

## Phase 2 · audio foundation implemented

- [x] Route clip and microphone samples through one AudioAnalyzer. Share Exhibition Analysis across all three root scenes. Keep the 12 profile routes and existing renderer bindings.
- [x] Publish normalized level, eight bands, bass/mid/high and a spectral-flux beat. Clear signals on input change, pause and disable.
- [x] Measure warmed main-thread allocations in Unity 6000.7.1f1 using an isolated project copy and temporary batch probes.

### Verification · 2026-12-18

All three scenes resolved the preset and 12-channel profile. At both 44.1 and 48 kHz, 32, 75, 175, 420, 1000, 2350, 5500 and 13000 Hz peaked in successive bands. An initial 75 Hz failure exposed missing Hz-to-bin conversion. All 48 cases passed after correction. Repeating a fixed window let the initial beat decay below 0.01. Silence reduced level below 0.0001. A 100 Hz tone drove legacy bass to 0.937. Each scene measured 0 B across 600 warmed Process + Publish calls using GC.GetAllocatedBytesForCurrentThread.

Play Mode in AudioTest and the textured exhibition played First Light and produced nonzero level. Pause cleared level, resume and next/previous switched transport, and disable cleared level and legacy volume. Each scene measured 0 B across 120 extra direct manager Update calls during playback. The exhibition listener bypass measured 0 B across 600 direct calls. These probes exclude startup, input changes, actual audio-thread allocations and whole-frame costs. An editor SearchDatabase startup exception occurred on the AudioTest run and did not recur on the exhibition run.

### Manual checks still open

- [ ] Verify microphone permission, denial, device removal, pause and return to Clip on hardware. Confirm no monitoring or feedback. Compare visual response in both modes.
- [ ] Listen while walking across the room with clip playback. Check active filtering and microphone allocations in the Profiler. No listening or visual comparison performed.

## Phase status

|Phase|Acceptance criteria|Status|
|---|---|---|
|3|Shared HLSL, material checks, palette, optics, camera and performance|Implemented|
|4|[Asset inventory and license records](ASSETS.md) · 11 texture references, six matching file digests, no imports|Reviewed|
|5|Portrait preset, 60 fps timing, verified export and loop assessment|Export verified, real-time budget unconfirmed|

## Phase 5 · First Light portrait · 2026-12-18

- Exported [FLORA-First-Light.mp4](Recordings/FLORA-First-Light.mp4) locally using Unity 6000.7.1f1 Metal in an isolated copy and [the encoder](Tools/encode-portrait.sh). Recordings is Git-ignored. See [reproduction instructions](README-FLORA-Unity6.md#first-light-の縦動画を書き出す).
- H.264 1080×1920, 960 decoded frames at 60/1, AAC mono 48 kHz. Both streams start at zero and last 16 s. Sorted video packet timestamps matched n/60 within 0.34 microseconds. The analyzer centers its 2048-sample window at 800n. Decoded AAC and source PCM had 768000 samples each, zero-sample cross-correlation lag and correlation 0.99987. This tests mux alignment, not subjective beat response.
- Inspected frames 0, 240, 480, 720 and 959. A 24-frame overlap blends into the preceding cycle at matching audio positions. At 180×320 grayscale, mean absolute change from last to first was 1.51/255, versus median 0.74 and p95 1.48 across adjacent pairs including wrap. No duplicate neighbors. The seam is measurable, not a claim of mathematically periodic motion. No listening test.
- First run averaged 2.13 ms for Camera.Render and 15.18 ms for blocking readback plus copy, excluding file writes. A separate instrumented run with disk frame writes disabled recorded 0 B of managed allocation in the offline analysis and publish block over 960 frames. Editor CPU frame time averaged 19.14 ms (p95 26.67 ms) with readback and diagnostic logging. Only 30 of 960 GPU timings were positive (median 38.04 ms). Missing values were excluded. This does not establish a sustained 16.67 ms player budget. The encoded movie uses a fixed offline clock.
