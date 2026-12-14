# FLORA: Harmonic Geometry

Unity source staging package for a monochromatic, audio-reactive VRChat exhibition. This archive is not a complete Unity project, a built world, or a published VRChat instance. It does not replace `Packages/` or `ProjectSettings/`.

## Intended target

- Use a **VRChat Worlds** project with the Built-in Render Pipeline and VRChat's [supported Unity version](https://creators.vrchat.com/sdk/upgrade/current-unity-version/) (2022.3.22f1 when checked).
- Use the Worlds SDK/UdonSharp and [AudioLink](https://github.com/llealloo/vrc-udon-audio-link) via the package workflow supported by your project. Do not upgrade a VRChat project to Unity 6 to use this archive.
- Use [Creator Companion](https://creators.vrchat.com/sdk/) on Windows or the [official VPM CLI instructions](https://vcc.docs.vrchat.com/vpm/cli/) on macOS. Plan to perform actual PCVR client validation on Windows.
- Import only after inspecting the existing project and confirming there are no conflicting `Assets/Flora` files. Keep a version-control checkpoint or backup. The archive does not include a Unity license, music, or any paid assets.

## Authoring workflow

1. Open **Tools → FLORA → 01 - World settings**. Edit the world recipe in the Inspector; assign an AudioClip there or use the generated diagnostic audio for the first test.
2. Choose **Build new world** in the Inspector or **Tools → FLORA → 02 - Build new world**. The builder writes `Assets/Flora/Scenes/Flora_World.unity` (a unique variation if that path is occupied), with its baked assets under `Assets/Flora/Generated/`. Open the result by itself. **03 - Build audio test** creates a smaller diagnostic scene.
3. In the resulting scene, change the audio manager's clip through the Inspector, not through code. Edit the world recipe before building another variant. Use the geometry tools to bake new meshes, and each Material Inspector to retune its audio-to-visual controls.
4. The drag-and-drop workflow is for the author in Unity, not for visitors to an uploaded world.

## Acceptance checklist in the actual Unity project

1. Let Unity import and compile all source and packages; check C# and shader errors. Generate a new FLORA scene and inspect references and the VRChat Scene Descriptor/spawn. Do not replace an unrelated scene.
2. Assign a local or appropriately licensed test AudioClip in the audio manager; verify start/pause, clip replacement, consistency between the playback and analysis source, and behavior with audio removed.
3. Use test clips with individual low, mid, high and transient signals. Check which approximate controls respond; do not interpret these as separated stems.
4. Walk from The Seed through Fibonacci Garden, Harmonic Cathedral and The Resonance Core to Silent Bloom. Inspect colliders, clearance, spawn, fall/respawn, mirrors and visibility; test with and without motion reduction.
5. Use the official [Build & Test](https://creators.vrchat.com/worlds/udon/using-build-test/) flow on a supported setup. Test non-VR, stereo VR, and two clients including a late join. Record the machine, headset, resolution and quality setting for measured performance. Do not publish automatically.

A standalone C# geometry test used substitute vector/mesh APIs: deterministic topology in all five flower families, a vertex cap check, and 90 seeded finite/index checks passed. This does not exercise Unity mesh APIs or shaders. Unity import, Udon compilation, render quality, network synchronization and runtime performance are not established by source-level checks.
