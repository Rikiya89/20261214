# FLORA / Botanical meshes

All five families are original procedural geometry. No external model, raw camera input, readback or runtime mesh generation is needed. The recipes and builder live under Editor; a baked flower needs only a MeshFilter, a MeshRenderer and a compatible material.

## Edit without C#

1. In the Project window, choose **Create → FLORA → Flower recipe** or select a generated recipe. Choose the family, then **Load family defaults**. This resets the shape controls but keeps the material and seed.
2. Change parameters, click **Generate / regenerate mesh preview** and expand the preview at the bottom of the Inspector. Drag the mesh to orbit. The preview is a shape inspection, not the audio shader or final lighting.
3. **Bake / update mesh…** writes a Mesh asset. To refresh a generated flower, choose its existing mesh file, **not** its recipe. References to that mesh remain intact. Duplicate the mesh first if the old version matters. For an independent variant, select a double-sided material, then **Bake mesh + new prefab…**; drag the new prefab into a scene. Reassigning a recipe material alone does not replace material overrides on existing prefab instances.
4. To generate another world with a custom shape, assign the recipe to its matching family slot in the world recipe before building. Slots enforce their assigned family.

| Family | Shape controls | Default vertices / triangles |
|---|---|---:|
| Fibonacci | Floret count, radius, half-width, length and twist. The golden angle places each root on a square-root radial distribution. | 2,244 / 3,400 |
| Rose | Count repeats the blades. Symmetry is k in each local rose window; width limits that window. Curvature raises or lowers the arch. | 1,323 / 2,240 |
| Gielis | Count is the number of nested shells. Symmetry = m. Use an even integer for a naturally periodic seam. a, b, n1, n2 and n3 set the contour. | 5,418 / 9,984 |
| Spiral | Arm count, turns, spiral A and B, height, thickness and twist. Increase vertical resolution for more turns. | 2,555 / 4,320 |
| Branch | Depth, forks per node, branching angle, scale reduction, rotation. Width is stem radius; length and thickness shape the terminal leaves. | 1,606 / 1,980 |

**Scale and safety.** Local Y is up. One unit is one metre before Transform scaling. Size includes the swept shape, not just the starting radius. Bounds padding adds culling margin on both sides; raise it for strong displacement. Blades and shells are open surfaces with ridge depth rather than solid volumes. The Gielis radial multiplier is bounded to exp(-5)…exp(1.4); logarithmic radius stops at four times the initial recipe radius. Above 65,000 vertices the editor stops the bake rather than producing a partial asset. For large trees reduce depth or fork count first.

**Shader streams.** UV0 = cross-section and longitudinal coordinate. UV1 = clamped horizontal radius relative to recipe radius and phase. Vertex RGBA = growth, phase, edge mask, 1. Open petals and shells look best with backface culling off. These are decorative meshes, not walkable colliders. Do not repurpose UV1 as lightmap coordinates without adjusting the shader.

**Validation.** Run **Tools → FLORA → Geometry → Verify All Families** in the Unity Editor. This exercises repeatability, vertex/index streams, bounds and the oversize guard. The counts above were measured from the C# builder using temporary CPU-side vector/mesh stand-ins, not Unity. Five defaults, the overflow guard and 90 random finite/index trials passed that isolated test. The included proof image is a CPU mesh projection, not a captured Unity scene. Unity Editor previews, asset writes, actual normal/tangent generation and VRChat rendering still require local verification.
