using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Flora
{
    public static class FloraGeometryChecks
    {
        [MenuItem("Tools/FLORA/Geometry/Verify All Families")]
        public static void Run()
        {
            foreach (FloraFamily family in Enum.GetValues(typeof(FloraFamily)))
            {
                FloraFlowerSpec spec = FloraGeometry.Default(family, 19);
                Mesh first = null, second = null;
                try
                {
                    first = FloraGeometry.Build(spec);
                    second = FloraGeometry.Build(spec);
                    Vector3[] a = first.vertices, b = second.vertices;
                    int[] indices = first.triangles, check = second.triangles;
                    Require(a.Length > 0 && a.Length <= 65000 && a.Length == b.Length, "vertex count");
                    Require(first.uv.Length == a.Length && first.uv2.Length == a.Length &&
                            first.colors32.Length == a.Length && first.normals.Length == a.Length, "vertex streams");
                    Require(indices.Length > 0 && indices.Length % 3 == 0 && indices.Length == check.Length, "topology");
                    for (int i = 0; i < a.Length; i++)
                    {
                        Require(a[i].Equals(b[i]), "non-deterministic vertex");
                        Require(first.bounds.Contains(a[i]), "invalid vertex or bounds");
                    }
                    for (int i = 0; i < indices.Length; i++)
                        Require(indices[i] == check[i] && indices[i] >= 0 && indices[i] < a.Length, "index or determinism");
                    Debug.Log("FLORA · " + family + "  " + a.Length + " vertices / " + indices.Length / 3 + " triangles");
                }
                finally
                {
                    if (first) Object.DestroyImmediate(first);
                    if (second) Object.DestroyImmediate(second);
                    Object.DestroyImmediate(spec);
                }
            }
            var over = FloraGeometry.Default(FloraFamily.Branch);
            Mesh extra = null;
            try
            {
                over.branchingDepth = 6; over.branchingFactor = 4;
                bool stopped = false;
                try { extra = FloraGeometry.Build(over); }
                catch (InvalidOperationException e) { stopped = e.Message.Contains("65,000"); }
                Require(stopped, "vertex guard");
            }
            finally { if (extra) Object.DestroyImmediate(extra); Object.DestroyImmediate(over); }
            Debug.Log("FLORA · geometry checks passed.");
        }

        static void Require(bool condition, string assertion)
        {
            if (!condition) throw new InvalidOperationException("FLORA geometry check failed: " + assertion);
        }
    }
}
