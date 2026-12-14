// FLORA · authoring only. Generated objects have no custom geometry behaviours.
using UnityEngine;

namespace Flora
{
    public enum FloraFamily { Fibonacci, Rose, Gielis, Spiral, Branch }

    [CreateAssetMenu(fileName = "Flower", menuName = "FLORA/Flower recipe")]
    public sealed class FloraFlowerSpec : ScriptableObject
    {
        [Header("01   •   Morphology")]
        public FloraFamily family;
        [Tooltip("Deterministic phase and orientation. Changing the seed never calls UnityEngine.Random.")]
        public int seed = 1;
        [Tooltip("Fibonacci florets, rose petals, layered Gielis shells or spiral arms.")]
        [Range(1, 256)] public int petalCount = 34;
        [Tooltip("Subdivisions across a blade or around a stem. For Gielis, segments per symmetry sector.")]
        [Range(3, 32)] public int radialResolution = 5;
        [Tooltip("Lengthwise segments per surface. For branches, also controls taper subdivisions.")]
        [Range(2, 96)] public int verticalResolution = 10;
        [Tooltip("Horizontal scale in metres before the object's Transform.")]
        [Range(.01f, 20f)] public float radius = 1f;
        [Range(.01f, 20f)] public float height = .52f;
        [Tooltip("Petal half-width relative to radius; for branches, stem radius.")]
        [Range(.002f, 1f)] public float petalWidth = .105f;
        [Tooltip("Longitudinal multiplier for petals and branch tips.")]
        [Range(.01f, 3f)] public float petalLength = .37f;
        [Tooltip("Petal ridge depth relative to radius. Spiral: radius of the tube.")]
        [Range(.0005f, .4f)] public float thickness = .025f;
        [Tooltip("Longitudinal bow. Negative values reverse the bow.")]
        [Range(-2f, 2f)] public float curvature = .22f;
        [Tooltip("Turn from root to tip, in degrees.")]
        [Range(-720f, 720f)] public float twist = 19f;
        [Tooltip("Rose k (positive); in Gielis this is m. Integer even m closes with arbitrary n2/n3.")]
        [Range(.25f, 32f)] public float symmetry = 7f;

        [Header("02   •   Gielis    /    m = symmetry")]
        [Range(.05f, 4f)] public float a = 1f;
        [Range(.05f, 4f)] public float b = 1f;
        [Range(.05f, 32f)] public float n1 = .45f;
        [Range(.05f, 32f)] public float n2 = 1.4f;
        [Range(.05f, 32f)] public float n3 = 1.4f;

        [Header("03   •   Logarithmic spiral")]
        [Tooltip("a as an initial radius fraction. The radius is clamped at four times the recipe radius.")]
        [Range(.001f, 1f)] public float spiralA = .07f;
        [Range(-.5f, .5f)] public float spiralB = .19f;
        [Range(.1f, 6f)] public float turns = 2.15f;

        [Header("04   •   Recursive tree")]
        [Range(0, 6)] public int branchingDepth = 3;
        [Range(2, 4)] public int branchingFactor = 3;
        [Range(5f, 85f)] public float branchingAngle = 32f;
        [Range(.25f, .88f)] public float scaleReduction = .67f;
        [Range(-180f, 180f)] public float branchRotation = 137.508f;

        [Header("05   •   Standalone prefab")]
        [Tooltip("Use a FLORA surface material, ideally double-sided for open petals. Not needed for a mesh-only bake.")]
        public Material material;
        [Tooltip("Extra local padding on each side. Increase for stronger vertex animation.")]
        [Range(0f, 10f)] public float boundsPadding = .5f;
    }
}
