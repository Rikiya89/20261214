# FLORA · Phase 4 asset review

Reviewed 2026-12-18 against [the Unity 6 exhibition](Assets/Flora/Scenes/Flora_World_Exhibition_Textured.unity) at `55cb735`. Scope excludes the separate VRChat project and Unity packages.

**Keep the current set for the portrait render.** The glass petals and contours use procedural shading. The deck, reveals and walls already have dedicated surface maps, and the scene references its own [Hall cubemap](Assets/Flora/Graphite/Noir/Hall.asset). A replacement HDRI would change the reflected room. No missing surface justifies another pack, model or shader dependency. No assets were downloaded or imported.

## Texture inventory

All 11 JPEGs are reachable via serialized GUIDs from the exhibition. Detailed Surfaces is enabled. References establish dependencies, not visibility in every shot. Licenses below are transcribed from the linked project records. Publisher pages could not be independently rechecked during this review.

|Source|Use and included 1K maps|Recorded license and evidence|
|---|---|---|
|[Concrete 034](https://ambientcg.com/view?id=Concrete034) · ambientCG, Lennart Demes|Piers and graphite masonry · color, GL normal, roughness|CC0 1.0 · [Graphite record](Assets/Flora/Graphite/README.md#texture-license)|
|[Metal 010](https://ambientcg.com/view?id=Metal010) · ambientCG|Threshold and brushed trim · GL normal, roughness|CC0 1.0 · [Folio record](Assets/Flora/Graphite/Folio/Credits.md)|
|[Slate Floor](https://polyhaven.com/a/slate_floor) · Poly Haven|Deck · diffuse, GL normal, roughness|CC0 1.0 · [Folio record](Assets/Flora/Graphite/Folio/Credits.md)|
|[Volcanic Rock Tiles](https://polyhaven.com/a/volcanic_rock_tiles) · Poly Haven, Charlotte Baglioni|Wall course · diffuse, GL normal, roughness|CC0 1.0 · [Ash record](Assets/Flora/Graphite/Ash/Credits.md)|

Local checks matched all three Slate MD5 values and all three Volcanic SHA-256 values. Concrete and Metal records identify source ZIPs by SHA-256. Those archives are absent, so the five extracted JPEGs have no independent checksum comparison here.

Publisher references include [ambientCG](https://docs.ambientcg.com/license/), [Poly Haven](https://polyhaven.com/license) and [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

## Shader and sound

- [SilverFans.shader](Assets/Flora/Graphite/SilverFans/SilverFans.shader) adapts Volumetric Lines URP by Johannes Unterguggenberger, © 2016. Keep the [MIT notice](Assets/Flora/Graphite/SilverFans/LICENSE.txt) with copies or substantial portions of the adapted code. [Source revision and changes](Assets/Flora/Graphite/SilverFans/Source.md).
- The scene references [Flora - First Light.wav](Assets/Flora/Audio/Flora%20-%20First%20Light.wav). [FloraAudioSetup.cs](Assets/Flora/Scripts/Editor/FloraAudioSetup.cs) synthesizes a 16-second track at that path only when missing. This review did not regenerate or byte-compare the WAV. Replacement songs need their own provenance record.

## Conditional manual import

Only reconsider [Slate Floor](https://polyhaven.com/a/slate_floor) at 2K if the lower foreground visibly loses grain in the Phase 5 portrait shot. First compare the same frame with Detailed Surfaces on and off to isolate the deck. If the issue is confirmed, verify the publisher license, record the source files and hashes here, then test the higher-resolution maps on a scene copy. Preserve tiling, normal convention and color-space settings. Compare the same framing and audio time for detail, shimmer and texture memory before adopting the change. No import is pending.
