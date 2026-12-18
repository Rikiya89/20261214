# FLORA • Phase 0 review

2026-12-18 · root project at 60a0a78 · read-only inspection of project content. Only this report and progress.md are deliverables for this phase.

**Use the textured exhibition as the portfolio scene.** Assets/Flora/Graphite/README.md:3–8 identifies the curated version and Library/LastSceneManagerSetup.txt:2–4 confirms it was last active. Keep Flora_World and Flora_AudioTest as regression scenes. FLORA-VRChat is a separate 2022 project outside the root import path. Its untracked capture work was left alone.

## Phase 1 update · 2026-12-18

Open the root with **Unity 6000.7.1f1 LTS (d6f3d73be958)**. Unity’s [release registry](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.7.1f1&limit=1) identifies this forward LTS release. The [previous editor](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.6.7f1&limit=1) was on the Supported stream. The original findings below describe commit 60a0a78 unless marked Phase 1.

The editor generated ProjectVersion.txt during migration of an isolated copy. URP 17.7.0, Input System 6.7.0 and uGUI 2.7.0 match its built-in packages. No new dependencies. Unity upgraded the URP settings, two profiles and 16 materials to material version 11, including reflection defaults on four graph materials. Kept the original IDE and collaboration versions. Excluded the generated PackageManager.policy and the Project Auditor rewrite that cleared existing thresholds. Unity may recreate those local changes on open.

FloraSongPicker.cs:10–11 declares manual static cleanup to resolve UAL0010 and UAL0013. Clean already aborts and disposes the preview request, destroys its clip and unregisters callbacks. No obsolete API calls surfaced in the LTS compile. No project renderer features needed porting. The installed URP Runtime/Settings/RenderGraphSettings.cs:66 returns false for compatibility mode. SSAO AAOPass.cs:72 and GTAOPass.cs:503 implement RecordRenderGraph.

### LTS batch verification

An isolated editor-only verifier opened the exhibition, rendered the main camera into a 540×960 temporary texture, compiled material passes and checked each project shader with ShaderData.Pass.CompileVariant for StandaloneOSX Metal. All 48 default vertex/fragment stages passed, plus 32 selected linear fog or clustered additional light stages. The same 57 materials qualified and nine failed on both 6.6 and 6.7. See the material table below. No generated verifier files were added to Assets.

Selected batch log lines follow. The final run had zero compiler diagnostics or shader warnings. A licensing access-token refresh failed, then entitlement resolution succeeded. Earlier forced-exit tests logged a Package Manager broken pipe. Normal batch shutdown succeeded. Initial import also logged unsupported Unity package shaders. No Play Mode, Frame Debugger, exhaustive keyword combinations, graphics backends beyond Metal, visual comparison, GC or frame-time verification.

```text
Unity Editor version:    6000.7.1f1 (d6f3d73be958)
CHECK SRP True pipeline=PC_RPAsset (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)
CHECK Pipeline PC_RPAsset (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset) GPU Metal
CHECK SHADER Assets/Flora/Graphite/Veil/Veil.shader stages=6 errors=0
CHECK SHADER Assets/Flora/Graphite/Mainstage/Facade.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Shaders/Botanical/FloraGraphiteGlass.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Graphite/SeedChoir/SilverSeed.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Shaders/Environment/FloraEnvironment.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Graphite/MoonSilk.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Shaders/Botanical/FloraBotanical.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Graphite/Noir/Lamina.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Graphite/Mainstage/Canopy.shader stages=2 errors=0
CHECK SHADER Assets/Flora/Graphite/Ash/Ash.shader stages=6 errors=0
CHECK SHADER Assets/Flora/Graphite/Noir/Obsidian.shader stages=4 errors=0
CHECK SHADER Assets/Flora/Graphite/GraphiteRelief.shader stages=6 errors=0
CHECK SHADER Assets/Flora/Graphite/Noir/Palladium.shadergraph stages=20 errors=0
CHECK SHADER Assets/Flora/Graphite/Vault/Vault.shader stages=6 errors=0
CHECK SHADER Assets/Flora/Graphite/SilverFans/SilverFans.shader stages=2 errors=0
CHECK TOTAL shaders=15 stages=80 materials=66 errors=0 warnings=0
Exiting batchmode successfully now!
[ExitDontLaunchBugReporter] Exiting without the bug reporter. Application will exit with return code 0
```

## Phase 0 editor and rendering

- ProjectSettings/ProjectVersion.txt:1–2 pins **6000.6.7f1 (b22767f04f04)**. It is installed locally. Packages/manifest.json:8 and packages-lock.json resolve **URP 17.6.0**. The version string alone does not establish LTS status. Official release lookup failed, so verify the support stream before selecting a migration editor. No manual version edits or downgrade.
- ProjectSettings/GraphicsSettings.asset:40 has no fallback pipeline. QualitySettings.asset:7,51,105,136 selects PC for Standalone. Assets/Settings/PC_RPAsset.asset:19–29,72 uses PC_Renderer, HDR, opaque texture, scale 1, MSAA 1 and SRP Batcher. Mobile_RPAsset.asset at the same lines uses Mobile_Renderer, HDR, no opaque texture, scale 0.8, MSAA 1 and batching. Exhibition camera inherits renderer and opaque texture settings (scene:6920–29).
- PC_Renderer.asset:36–39,71–73 enables package SSAO. Mobile_Renderer.asset:29 has no features. No project ScriptableRendererFeature, ScriptableRenderPass or legacy Execute/OnCameraSetup pass to port. UniversalRenderPipelineGlobalSettings.asset:403–405 references RenderGraphSettings. In installed URP Runtime/Settings/RenderGraphSettings.cs:66 compatibility returns false. Runtime/Passes/ScreenSpaceAmbientOcclusion/AAOPass.cs:89 and GTAOPass.cs:413 implement RecordRenderGraph. This establishes the configured path only.
- No Cinemachine, Recorder or VFX Graph. Input System is present. No package addition proposed.

## Prioritized findings and fixes

Paths below are relative to Assets/Flora unless qualified. Scene means Scenes/Flora_World_Exhibition_Textured.unity. No confirmed critical defect in the current source. Major items affect delivery, response or rendering. Minor items need targeted refinement or measurement.

|Priority / severity|Evidence|Finding and proposed fix|
|---|---|---|
|1 major|ProjectSettings/ProjectVersion.txt:1, Logs/Editor.log:2359,2987–88,10035–45,18994|LTS and clean compilation remain unverified. Historical CS0246, CS0618 and Metal/include errors have different current source. FloraAudioManager.cs:3 exists, Scripts/Editor/FloraChannelProfileInspector.cs:13 and FloraAudioSetup.cs:74 use FindAnyObjectByType, Graphite/Ash/Ash.shader:79 uses castTone and Graphite/Noir/Lamina.shader:53 includes ../Iris.hlsl. No old FindObjectOfType or Rigidbody.velocity found. Confirm support stream, compile cleanly, inspect all shaders on Metal and fix only reproducible issues.|
|2 major|ProjectSettings/EditorBuildSettings.asset:8–10, ProjectSettings/QualitySettings.asset:86, Scripts/Runtime/FloraWalk.cs:24–76|Only SampleScene is enabled in the default build list. Number keys jump between zones. No project 9:16 capture route or fixed 60 fps control found. Explicitly target the exhibition for capture, preserve interactive controls, add an opt-in timed camera path with eased transitions, subtle beat impulse and restore settings on exit. Use a dedicated build profile if a player is needed.|
|3 major|Scripts/Runtime/FloraAudioManager.cs:40–43,119–137, Generated/Exhibition_20261214_114343/Exhibition Channels.asset:28–205|2,048 spectrum values, Blackman–Harris, 512-sample RMS, fixed gain and clamp. Seven manually spaced musical ranges plus three overlapping percussion windows. Implement one 1,024-value analyzer with eight logarithmic bands, bounded rolling peaks, silence floor and preset tuning. Keep legacy routes derived from the same spectrum.|
|4 major|Scripts/Runtime/FloraAudioManager.cs:138–157, FloraIris.cs:200–203, FloraNoir.cs:107–110|Beat uses RMS above 1.18× an exponential baseline plus a fixed threshold. Kick drives several accents. Existing cooldown, decay, asymmetric attack/release and extra smoothing are useful. Add positive per-bin spectral flux against recent flux statistics, cooldown and a decaying beat. Keep kick distinct and avoid smoothing away the attack. Reset history on source changes.|
|5 major|Scripts/Runtime/FloraAudioManager.cs:70–108, FloraListeningWalk.cs:80–112|Playlist enforcement would replace a microphone clip. Give input selection one owner, handle permission, startup latency, disconnect and stop, prevent speaker feedback, preserve clip controls and test position-dependent filtering with both inputs.|
|6 major|Scripts/Runtime/FloraAudioManager.cs:56–62,160,175–180, Shaders/Core/FloraSurface.hlsl:4–12,33–39|Texture upload every frame and shared state on renderer property blocks. Blocks inhibit SRP batching on affected draws. Publish common globals once, keep old routes through an adapter, remove shared overrides atomically and retain genuinely unique values. Hidden material properties can mask globals with the same name. Test cameras, pause and disable for stale state.|
|7 major|Graphite/GraphiteRelief.shader:71, Graphite/Noir/Lamina.shader:57, Graphite/Noir/Obsidian.shader:60–63, Shaders/Core/FloraSurface.hlsl:6–12|Relief floats, Lamina depth/refraction and Obsidian pane controls sit outside UnityPerMaterial. Move these material scalars into the shared buffer with consistent pass layouts. Leave textures and actual globals outside. Verify compatibility and draw reasons in Unity.|
|8 major|Graphite/Iris.hlsl:9–14, scene:18727–78,28152, Graphite/Noir/Optics.asset:13,63,91,131, Scripts/Runtime/FloraNoir.cs:123–139|Spectrum uses restrained silver/blue tones. Key and four practicals already respond through the lighting rig. Active profile contains Bloom, Color Adjustments, Tonemapping and White Balance. Runtime forces Neutral, bloom 0.29, threshold 0.83 and scatter 0.46. Extend the existing owner with ACES, vignette, threshold tuning and an audio-weighted accent Volume. Preserve low quality and reduced motion.|
|9 minor|Graphite/Noir/Lamina.shader:42–43,96–106, Obsidian.shader:45–46,116–126, Graphite/Mainstage/Canopy.shader:11–12, Graphite/SilverFans/SilverFans.shader:19–21|Overlapping glass, scene-color fetches and additive beams risk fill cost. Measure peak overlap and check mobile fallback. Keep float for geometry, phase, depth and UV derivatives. Test half only on bounded color intermediates after comparing HDR highlights and fine lines.|
|10 minor|Scripts/Runtime/FloraAudioManager.cs:41–62,97–160, FloraLiveMix.cs:22–33, FloraNocturne.cs:30–31,52|Arrays and blocks are reused. No obvious steady-state managed array allocation, LINQ or string formatting in analysis. Color and Vector constructions are structs. Profile Update, LateUpdate and audio callback after warm-up, separating startup, track changes and texture transfer costs. Reuse buffers and cached property IDs.|
|11 minor|ProjectSettings/GraphicsSettings.asset:40, ProjectSettings/QualitySettings.asset:51,105|Both quality tiers specify URP. A future tier without an override would have no URP fallback. Verify active pipeline per tier and set a URP default if needed.|

## Audio and code map

Scene:7181–7200,7265,7290 binds Audio Manager to AudioSource 334955128, First Light, loop on, quality 1 and Exhibition Channels. The WAV header gives 768,000 mono samples at 48 kHz, 16 seconds or 960 frames at 60 fps. Neither audio seam nor animation closure is verified.

Under Scripts/Runtime, FloraAudioManager.cs owns transport, analysis and publishing. FloraChannelProfile.cs defines the ScriptableObject. Slots 0–6 span 20 / 60 / 250 / 500 / 2000 / 4000 / 8000 / 11800 Hz. Slots 7–9 are kick 40–155, snare 250–2200 and hat 5100–11000 Hz. Slots 10–11 are level and beat. Analysis reads channel zero. FloraListeningWalk.cs filters the audio in OnAudioFilterRead and supplies optical bias.

- CPU levels[12] → red channel of point-filtered 12×1 RGBAHalf _FloraBus. RefreshLocal binds this with _FloraState, _FloraSpeed, _FloraBrightness and _FloraLocalPlayerPos to matched renderers. FloraSurface.hlsl reads four _Route0…3 / _Limit0…3 pairs with zone gating. No existing _Audio* contract or GraphicsBuffer on this path.
- FloraIris.cs sets camera-scoped _FloraIris, _FloraTransit, _FloraFinish and _FloraSlateAlbedo, _FloraSlateNormal, _FloraSlateRough, _FloraSteelNormal, _FloraSteelRough. FloraNoir.cs publishes _NoirFill, _NoirBand, _NoirGlass, _NoirMix and _NoirMap around the gallery camera and drives optics. Iris.hlsl and Noir.hlsl distribute these signals. Palladium.shadergraph calls Palladium.hlsl (graph:1450–51).
- FloraMainstage.cs → _OrbitSignal, _StageSignal, _StageTrim for Veil, Facade and Canopy. FloraLaserFan.cs → _Trace, _Mix, _Cue, _Gain for SilverFans. FloraSeedChoir.cs → _Score, _Power, _Relay for SilverSeed. FloraExhibitionPulse.cs scales petals and sets ripple _BaseColor. These use property blocks.
- FloraNocturne.cs animates lights, petals and filaments. FloraLiveMix.cs modulates particles. FloraWalk.cs owns input, navigation and view.
- Scripts/Editor contains FloraAudioSetup.cs, FloraSongPicker.cs and FloraChannelProfileInspector.cs for audio configuration, FloraFlowerInspector.cs, FloraFlowerSpec.cs and FloraSurfaceInspector.cs for authoring, FloraGeometry.cs and FloraGeometryChecks.cs for meshes and validation, FloraWorldRecipe.cs, FloraWorldBuilder.cs and FloraExhibition.cs for scene generation. Assets/TutorialInfo/Readme.cs and Assets/TutorialInfo/Editor/ReadmeEditor.cs are template code.

## Visual direction and approval plan

The saved FLORA-Checks/Glass-Bevel-Live.png shows a 1600×1000 view. Fine silver contours, dotted spirals and side rings compete with the central rosette. A centered portrait crop loses the flanks. Preserve the glass and dark architecture, light the inner whorl mint (#00FF9F), roll cyan (#00CFFF) toward violet (#8B00FF) through the mids and reserve pink (#FF006E) for short accents. Frame the whole rosette vertically, then ease toward the petal edges. Compare silence, isolated bands and peaks for line separation. This is reference-image review, not current playback.

1. Confirm LTS branch and establish a clean editor, shader and Frame Debugger baseline. Phase 1 migration only if necessary.
2. Phase 2 introduces AudioAnalyzer, preset and input routing. Publish _AudioLevel, _AudioBass, _AudioMid, _AudioHigh, _AudioBeat and _AudioBands as two Vector4s for the bands. Check silence, tones, transients, playlist changes and old routes.
3. Phase 3 adds AudioReactive.hlsl, fixes material layouts, maps bass to shape, mids to hue, highs to detail and beat to light and camera. Reuse FloraNoir and add a small capture rig. Compare the three scenes and profile at peak.
4. Phase 4 is optional. Existing textures and geometry appear sufficient. Document any justified licensed candidates in ASSETS.md before manual import. No downloads.
5. Phase 5 validates 1080×1920 at 60 fps, audio sync and seam. Measure CPU/GPU against 16.67 ms and audio GC against 0 B/frame. Commit each approved phase separately.

## Phase 0 verification boundary

Reviewed source, serialized references, installed package code, historical log and saved still. No active editor lock. No editor launch, import, script evaluation, Play Mode, fresh compile, shader variant test, Frame Debugger, Profiler or export during read-only review. No clean-console, per-draw batching, GC or frame-time claim. Workflow references consulted include unity-cli.md, unity-pipeline.md and validate-urp-render-graph-renderer-feature.md.

## Shader inventory

Paths relative to Assets/Flora. No compute shaders, VFX Graphs or Shader Graph subgraphs found.

- `Graphite/Ash/Ash.shader` — local UnityPerMaterial
- `Graphite/Folio.hlsl` — include
- `Graphite/GraphiteRelief.shader` — shared FloraSurface buffer
- `Graphite/Iris.hlsl` — include
- `Graphite/Mainstage/Canopy.shader` — local UnityPerMaterial
- `Graphite/Mainstage/Facade.shader` — local UnityPerMaterial
- `Graphite/MoonSilk.shader` — shared FloraSurface buffer
- `Graphite/Noir/Lamina.shader` — shared FloraSurface buffer
- `Graphite/Noir/Noir.hlsl` — include
- `Graphite/Noir/Obsidian.shader` — shared FloraSurface buffer
- `Graphite/Noir/Palladium.hlsl` — include
- `Graphite/Noir/Palladium.shadergraph` — generated code requires inspection
- `Graphite/SeedChoir/SilverSeed.shader` — local UnityPerMaterial
- `Graphite/SilverFans/SilverFans.shader` — local UnityPerMaterial
- `Graphite/Vault/Vault.shader` — local UnityPerMaterial
- `Graphite/Veil/Veil.shader` — local UnityPerMaterial
- `Shaders/Botanical/FloraBotanical.shader` — shared FloraSurface buffer
- `Shaders/Botanical/FloraGraphiteGlass.shader` — shared FloraSurface buffer
- `Shaders/Core/FloraSurface.hlsl` — include
- `Shaders/Environment/FloraEnvironment.shader` — shared FloraSurface buffer

## Material review

Phase 1 updated the SRP column from Unity 6000.7.1f1 on Metal, subshader 0, after rendering the exhibition camera. Layout remains the Phase 0 source assessment. Code 0 means compatible and code 10 means material properties outside UnityPerMaterial. This measures shader eligibility, not actual draw batching. Target means listed in the scene manager’s targets, subject to the sharedMaterial and hierarchy check. Other property blocks can still affect draws. Paths relative to Assets/Flora.

|Material|Shader|Layout|Target|Referenced in scene|SRP (6.7)|
|---|---|---|---|---|---|
|Generated/Exhibition_20261214_114343/Base 00 06 - Graphite ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 01 06B - Still ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 02 Stone.mat|Unlit.shader|URP package|—|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 03 Inlay.mat|Unlit.shader|URP package|—|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 04 04 - Approach.mat|FloraBotanical.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 05 05 - Wavefronts.mat|FloraEnvironment.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 06 01 - Silver petals.mat|FloraBotanical.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 07 02 - Ash petals.mat|FloraBotanical.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 08 07 - Spores.mat|FloraEnvironment.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Base 09 03 - Porcelain core.mat|FloraBotanical.shader|buffer present|yes|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Crystal 0.mat|FloraGraphiteGlass.shader|buffer present|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Crystal 1.mat|FloraGraphiteGlass.shader|buffer present|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Crystal 2.mat|FloraGraphiteGlass.shader|buffer present|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Gallery edges.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Kick.mat|Unlit.shader|URP package|—|yes|Compatible (0)|
|Generated/Exhibition_20261214_114343/Obsidian.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Palladium.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/Exhibition_20261214_114343/Velvet.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/World_20261214_111237/01 - Silver petals.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/02 - Ash petals.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/03 - Porcelain core.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/04 - Approach.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/05 - Wavefronts.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/06 - Graphite ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/06B - Still ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/07 - Spores.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111237/Inlay.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/World_20261214_111237/Stone.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/World_20261214_111239/01 - Silver petals.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/02 - Ash petals.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/03 - Porcelain core.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/04 - Approach.mat|FloraBotanical.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/05 - Wavefronts.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/06 - Graphite ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/06B - Still ground.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/07 - Spores.mat|FloraEnvironment.shader|buffer present|—|—|Compatible (0)|
|Generated/World_20261214_111239/Inlay.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Generated/World_20261214_111239/Stone.mat|Unlit.shader|URP package|—|—|Compatible (0)|
|Graphite/01 Honed graphite.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/02 Silent slate.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/03 Burnished reveal.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/04 Cast piers.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/05 Velvet stone.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/06 Carbon plinth.mat|GraphiteRelief.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/07 Silver reveals.mat|Unlit.shader|URP package|—|yes|Compatible (0)|
|Graphite/Ash/ASH.mat|Ash.shader|buffer present|—|yes|Compatible (0)|
|Graphite/Mainstage/Canopy.mat|Canopy.shader|buffer present|—|yes|Compatible (0)|
|Graphite/Mainstage/Lacquer.mat|Facade.shader|buffer present|—|yes|Compatible (0)|
|Graphite/Nocturne/01 Ink silk.mat|MoonSilk.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Nocturne/02 Pearl silk.mat|MoonSilk.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Nocturne/03 Porcelain.mat|MoonSilk.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Nocturne/04 Night garden.mat|MoonSilk.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Nocturne/05 Still garden.mat|MoonSilk.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Nocturne/06 Silver filaments.mat|FloraEnvironment.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Noir/01 Obsidian.mat|Obsidian.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/Noir/02 Glacier.mat|Lamina.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/Noir/03 Opal.mat|Lamina.shader|loose scalars|yes|yes|Incompatible (10)|
|Graphite/Noir/Anthracite flute.mat|Palladium.shadergraph|generated|—|yes|Compatible (0)|
|Graphite/Noir/Brushed shoulder.mat|Palladium.shadergraph|generated|—|yes|Compatible (0)|
|Graphite/Noir/Halo.mat|Palladium.shadergraph|generated|—|yes|Compatible (0)|
|Graphite/Noir/Outer arc.mat|Palladium.shadergraph|generated|—|yes|Compatible (0)|
|Graphite/SeedChoir/Seed finish.mat|SilverSeed.shader|buffer present|—|yes|Compatible (0)|
|Graphite/SilverFans/Silver fans.mat|SilverFans.shader|buffer present|—|yes|Compatible (0)|
|Graphite/Vault/Cast graphite.mat|Vault.shader|buffer present|yes|yes|Compatible (0)|
|Graphite/Veil/Palladium.mat|Veil.shader|buffer present|—|yes|Compatible (0)|
|Graphite/Veil/Vitreous.mat|Veil.shader|buffer present|—|yes|Compatible (0)|

## Phase 1 resolved package inventory

Packages/manifest.json and Packages/packages-lock.json contain 43 direct and 15 indirect dependencies including built-in modules.

|Package|Version|Origin|
|---|---|---|
|com.unity.burst|2.0.0|builtin, indirect|
|com.unity.collab-proxy|2.13.6|registry, direct|
|com.unity.collections|6.7.0|builtin, indirect|
|com.unity.ext.nunit|2.1.1|builtin, indirect|
|com.unity.graph-authoring|1.0.0|builtin, indirect|
|com.unity.ide.rider|3.1.0|registry, direct|
|com.unity.ide.visualstudio|2.0.28|registry, direct|
|com.unity.inputsystem|6.7.0|builtin, direct|
|com.unity.modules.accessibility|1.0.0|builtin, direct|
|com.unity.modules.adaptiveperformance|1.0.0|builtin, direct|
|com.unity.modules.ai|1.0.0|builtin, direct|
|com.unity.modules.androidjni|1.0.0|builtin, direct|
|com.unity.modules.animation|1.0.0|builtin, direct|
|com.unity.modules.assetbundle|1.0.0|builtin, direct|
|com.unity.modules.audio|1.0.0|builtin, direct|
|com.unity.modules.cloth|1.0.0|builtin, direct|
|com.unity.modules.director|1.0.0|builtin, direct|
|com.unity.modules.hierarchycore|1.0.0|builtin, indirect|
|com.unity.modules.imageconversion|1.0.0|builtin, direct|
|com.unity.modules.imgui|1.0.0|builtin, direct|
|com.unity.modules.jsonserialize|1.0.0|builtin, direct|
|com.unity.modules.particlesystem|1.0.0|builtin, direct|
|com.unity.modules.physics|1.0.0|builtin, direct|
|com.unity.modules.physics2d|1.0.0|builtin, direct|
|com.unity.modules.physicscore2d|1.0.0|builtin, direct|
|com.unity.modules.screencapture|1.0.0|builtin, direct|
|com.unity.modules.subsystems|1.0.0|builtin, indirect|
|com.unity.modules.terrain|1.0.0|builtin, direct|
|com.unity.modules.terrainphysics|1.0.0|builtin, direct|
|com.unity.modules.tetgen|1.0.0|builtin, direct|
|com.unity.modules.tilemap|1.0.0|builtin, direct|
|com.unity.modules.timelinefoundation|1.0.0|builtin, direct|
|com.unity.modules.ui|1.0.0|builtin, direct|
|com.unity.modules.uielements|1.0.0|builtin, direct|
|com.unity.modules.umbra|1.0.0|builtin, direct|
|com.unity.modules.unityanalytics|1.0.0|builtin, direct|
|com.unity.modules.unitywebrequest|1.0.0|builtin, direct|
|com.unity.modules.unitywebrequestassetbundle|1.0.0|builtin, direct|
|com.unity.modules.unitywebrequestaudio|1.0.0|builtin, direct|
|com.unity.modules.unitywebrequesttexture|1.0.0|builtin, direct|
|com.unity.modules.unitywebrequestwww|1.0.0|builtin, direct|
|com.unity.modules.vectorgraphics|1.0.0|builtin, direct|
|com.unity.modules.vehicles|1.0.0|builtin, direct|
|com.unity.modules.video|1.0.0|builtin, direct|
|com.unity.modules.wind|1.0.0|builtin, direct|
|com.unity.modules.xr|1.0.0|builtin, direct|
|com.unity.nuget.mono-cecil|1.11.6|registry, indirect|
|com.unity.nuget.newtonsoft-json|3.2.2|registry, indirect|
|com.unity.pipeline|1.1.0|registry, direct|
|com.unity.profiling.core|1.0.3|builtin, indirect|
|com.unity.render-pipelines.core|17.7.0|builtin, indirect|
|com.unity.render-pipelines.universal|17.7.0|builtin, direct|
|com.unity.render-pipelines.universal-config|17.7.0|builtin, indirect|
|com.unity.searcher|4.9.5|registry, indirect|
|com.unity.shadergraph|17.7.0|builtin, indirect|
|com.unity.test-framework|1.9.0|builtin, indirect|
|com.unity.test-framework.performance|6.7.0|builtin, indirect|
|com.unity.ugui|2.7.0|builtin, direct|
