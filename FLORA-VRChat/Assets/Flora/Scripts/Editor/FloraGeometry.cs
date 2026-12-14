using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Flora
{
    /// <summary>Editor-only, deterministic, one submesh per recipe. Never runs in a world.</summary>
    public static class FloraGeometry
    {
        const float Tau = 2f * Mathf.PI;
        const int VertexLimit = 65000;

        public static FloraFlowerSpec Default(FloraFamily family, int seed = 1)
        {
            var p = ScriptableObject.CreateInstance<FloraFlowerSpec>();
            p.family = family;
            p.seed = seed;
            p.name = "Flora_" + family;
            switch (family)
            {
                case FloraFamily.Rose:
                    p.petalCount = 7; p.symmetry = 7; p.petalWidth = .16f; p.petalLength = 1f;
                    p.radialResolution = 8; p.verticalResolution = 20; p.twist = 13f; break;
                case FloraFamily.Gielis:
                    p.petalCount = 3; p.symmetry = 8; p.radialResolution = 16; p.verticalResolution = 13;
                    p.height = .8f; p.petalLength = 1; p.petalWidth = .18f; p.twist = 28f; break;
                case FloraFamily.Spiral:
                    p.petalCount = 5; p.radialResolution = 6; p.verticalResolution = 72;
                    p.height = 1.4f; p.thickness = .018f; p.twist = 0; break;
                case FloraFamily.Branch:
                    p.radialResolution = 6; p.verticalResolution = 3; p.petalWidth = .055f;
                    p.height = 2; p.petalLength = .3f; p.thickness = .018f; p.twist = 6f; break;
            }
            return p;
        }

        public static Mesh Build(FloraFlowerSpec spec)
        {
            if (!spec) throw new ArgumentNullException(nameof(spec));
            return new Builder(spec).Generate();
        }

        public static Mesh Bake(FloraFlowerSpec spec, string assetPath)
        {
            ValidatePath(assetPath, ".asset");
            var previous = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if ((previous && !(previous is Mesh)) || (!previous && File.Exists(assetPath)))
                throw new InvalidOperationException("Destination is not a replaceable Mesh: " + assetPath);
            Mesh fresh = Build(spec);
            try
            {
                fresh.name = Path.GetFileNameWithoutExtension(assetPath);
                if (previous)
                {
                    // Keep the GUID and every prefab/scene reference to the existing baked mesh.
                    EditorUtility.CopySerialized(fresh, previous);
                    EditorUtility.SetDirty(previous);
                    AssetDatabase.SaveAssetIfDirty(previous);
                    return (Mesh)previous;
                }
                AssetDatabase.CreateAsset(fresh, assetPath);
                if (!AssetDatabase.Contains(fresh)) throw new IOException("Mesh bake failed: " + assetPath);
                return fresh;
            }
            finally
            {
                if (fresh && !AssetDatabase.Contains(fresh)) Object.DestroyImmediate(fresh);
            }
        }

        internal static void ValidatePath(string path, string extension)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) || path.Contains("\\")
                || path.Contains("//") || path.Contains("/./") || path.Contains("/../"))
                throw new ArgumentException("Expected an Assets/…/" + extension + " path.", nameof(path));
            string[] parts = path.Split('/');
            string parent = "Assets";
            for (int i = 1; i < parts.Length - 1; ++i)
            {
                string next = parent + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, parts[i])))
                    throw new IOException("Cannot create " + next);
                parent = next;
            }
        }

        sealed class Builder
        {
            readonly FloraFlowerSpec s;
            readonly int u, v, count;
            readonly float radius, height, width, length, thick, bend, twist, k, phase;
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(), uv1 = new List<Vector2>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> indices = new List<int>();

            internal Builder(FloraFlowerSpec spec)
            {
                s = spec;
                u = Mathf.Clamp(s.radialResolution, 3, 32);
                v = Mathf.Clamp(s.verticalResolution, 2, 96);
                count = Mathf.Clamp(s.petalCount, 1, 256);
                radius = Mathf.Clamp(s.radius, .01f, 20f);
                height = Mathf.Clamp(s.height, .01f, 20f);
                width = radius * Mathf.Clamp(s.petalWidth, .002f, 1f);
                length = radius * Mathf.Clamp(s.petalLength, .01f, 3f);
                thick = radius * Mathf.Clamp(s.thickness, .0005f, .4f);
                bend = Mathf.Clamp(s.curvature, -2, 2);
                twist = Mathf.Clamp(s.twist, -720, 720) * Mathf.Deg2Rad;
                k = Mathf.Clamp(s.symmetry, .25f, 32f);
                uint key = unchecked((uint)s.seed * 2654435761u + 2246822519u);
                phase = Tau * ((key >> 8) / 16777216f);
            }

            internal Mesh Generate()
            {
                switch (s.family)
                {
                    case FloraFamily.Fibonacci: Blades(true); break;
                    case FloraFamily.Rose: Blades(false); break;
                    case FloraFamily.Gielis: Shells(); break;
                    case FloraFamily.Spiral: Tendrils(); break;
                    case FloraFamily.Branch: Branch(Vector3.zero, Vector3.up, 0, 1f, phase); break;
                    default: throw new ArgumentOutOfRangeException(nameof(s.family));
                }
                if (indices.Count == 0) throw new InvalidOperationException("No non-degenerate triangles produced.");
                var mesh = new Mesh { name = "FLORA · " + s.family };
                try
                {
                    mesh.SetVertices(positions); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv1);
                    mesh.SetColors(colors); mesh.SetTriangles(indices, 0, false);
                    mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    Bounds b = mesh.bounds;
                    b.Expand(2f * Mathf.Clamp(s.boundsPadding, 0, 10)); mesh.bounds = b;
                    return mesh;
                }
                catch { Object.DestroyImmediate(mesh); throw; }
            }

            static Vector3 Out(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            static Vector3 Side(float a) => new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            static bool Valid(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
            static byte Byte(float x) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(x));

            void Point(Vector3 p, float x, float y, float growth, float angle, float edge)
            {
                if (positions.Count >= VertexLimit)
                    throw new InvalidOperationException("FLORA: 65,000 vertices exceeded. Lower resolution, petal count or branch depth.");
                if (!Valid(p.x) || !Valid(p.y) || !Valid(p.z) || !Valid(angle))
                    throw new InvalidOperationException("FLORA: non-finite vertex. Check recipe parameters.");
                float offset = Mathf.Repeat(angle / Tau, 1f);
                positions.Add(p); uv.Add(new Vector2(x, y));
                uv1.Add(new Vector2(Mathf.Clamp01(new Vector2(p.x, p.z).magnitude / radius), offset));
                colors.Add(new Color32(Byte(growth), Byte(offset), Byte(edge), 255));
            }

            void Tri(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                if (n.sqrMagnitude <= 1e-24f) return;
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            void Stitch(int start, int segments, int rows)
            {
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < segments; i++)
                    {
                        int a = start + j * (segments + 1) + i, b = a + segments + 1;
                        Tri(a, a + 1, b); Tri(a + 1, b + 1, b);
                    }
            }

            void Blades(bool fibonacci)
            {
                float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
                for (int n = 0; n < count; ++n)
                {
                    float f = Mathf.Sqrt(n / (float)Mathf.Max(1, count - 1));
                    float axis = phase + (fibonacci ? golden * n : Tau * n / count);
                    float start = fibonacci ? radius * f : .015f * radius;
                    float span = length * (fibonacci ? .58f + .42f * f : 1f);
                    float baseY = fibonacci ? height * .65f * (1 - f * f) : 0f;
                    int first = positions.Count;
                    for (int j = 0; j <= v; ++j)
                    {
                        float t = j / (float)v;
                        float contour = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.PI)), .65f);
                        float angle = axis + twist * t;
                        for (int i = 0; i <= u; ++i)
                        {
                            float x = i / (float)u, w = 2f * x - 1f;
                            // Rose boundary in each local polar window: r = a cos(k theta).
                            float theta = fibonacci ? 0f : w * Mathf.Min(1.54f / k, width / radius);
                            float r = start + span * t * (fibonacci ? 1f : Mathf.Cos(k * theta));
                            float fin = width * (.02f + contour) * w * (fibonacci ? .62f + .38f * f : .28f);
                            float lift = height * (fibonacci ? .25f + .43f * (1f - f) : 1f);
                            float y = baseY + lift * (t * t + bend * contour) + thick * (1f - w * w) * contour;
                            Vector3 p = Out(angle + theta) * r + Side(angle) * fin + Vector3.up * y;
                            Point(p, x, t, t, axis, Mathf.Abs(w));
                        }
                    }
                    Stitch(first, u, v);
                }
            }

            float Super(float phi)
            {
                float arg = k * phi * .25f;
                float left = Mathf.Pow(Mathf.Abs(Mathf.Cos(arg)) / Mathf.Clamp(s.a, .05f, 4), Mathf.Clamp(s.n2, .05f, 32f));
                float right = Mathf.Pow(Mathf.Abs(Mathf.Sin(arg)) / Mathf.Clamp(s.b, .05f, 4), Mathf.Clamp(s.n3, .05f, 32f));
                // Saturate in log space to prevent Inf or extreme geometry for tiny n1.
                return Mathf.Exp(Mathf.Clamp(-Mathf.Log(Mathf.Max(1e-20f, left + right)) / Mathf.Clamp(s.n1, .05f, 32f), -5, 1.4f));
            }

            void Shells()
            {
                int segments = Mathf.Max(24, u * Mathf.CeilToInt(k));
                for (int layer = 0; layer < count; ++layer)
                {
                    int first = positions.Count;
                    float f = layer / (float)count, axis = phase + f * Tau / k;
                    for (int j = 0; j <= v; ++j)
                    {
                        float t = j / (float)v;
                        for (int i = 0; i <= segments; ++i)
                        {
                            float x = i / (float)segments, phi = i == segments ? 0f : Tau * x;
                            float r = (.02f + .98f * t) * length * Super(phi) * (1f - .66f * f);
                            float y = height * (f * .35f + t * t * (.6f + f * .55f) + bend * Mathf.Sin(Mathf.PI * t));
                            y += width * t * t * Mathf.Cos(k * phi) + thick * Mathf.Sin(2f * k * phi) * t;
                            Point(Out(phi + axis + t * twist) * r + Vector3.up * y, x, t, t, axis, t);
                        }
                    }
                    Stitch(first, segments, v);
                }
            }

            void Tube(Vector3[] centers, float size, float tip, float angle, float low, float high)
            {
                int first = positions.Count, rows = centers.Length - 1;
                Vector3 normal = Vector3.zero;
                for (int j = 0; j <= rows; j++)
                {
                    float t = j / (float)rows;
                    Vector3 axis = (centers[Mathf.Min(j + 1, rows)] - centers[Mathf.Max(0, j - 1)]).normalized;
                    if (axis.sqrMagnitude < .5f) axis = Vector3.up;
                    normal -= Vector3.Dot(normal, axis) * axis;
                    if (normal.sqrMagnitude < .0001f)
                        normal = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right);
                    normal.Normalize();
                    Vector3 binormal = Vector3.Cross(axis, normal);
                    for (int i = 0; i <= u; i++)
                    {
                        float x = i / (float)u, phi = i == u ? 0f : Tau * x;
                        Vector3 offset = normal * Mathf.Cos(phi) + binormal * Mathf.Sin(phi);
                        Point(centers[j] + offset * Mathf.Lerp(size, tip, t), x, t, Mathf.Lerp(low, high, t), angle, 0f);
                    }
                }
                Stitch(first, u, rows);
            }

            void Tendrils()
            {
                for (int arm = 0; arm < count; arm++)
                {
                    float a = phase + Tau * arm / count;
                    var line = new Vector3[v + 1];
                    for (int j = 0; j <= v; j++)
                    {
                        float t = j / (float)v, theta = Tau * Mathf.Clamp(s.turns, .1f, 6f) * t;
                        float r = radius * Mathf.Min(4f, Mathf.Clamp(s.spiralA, .001f, 1f) * Mathf.Exp(Mathf.Clamp(s.spiralB, -.5f, .5f) * theta));
                        line[j] = Out(a + theta + twist * t) * r + Vector3.up * height * (t + .1f * bend * Mathf.Sin(theta));
                    }
                    Tube(line, thick, thick * .12f, a, 0, 1);
                }
            }

            void Branch(Vector3 root, Vector3 direction, int depth, float scale, float angle)
            {
                int max = Mathf.Clamp(s.branchingDepth, 0, 6), forks = Mathf.Clamp(s.branchingFactor, 2, 4);
                float shrink = Mathf.Clamp(s.scaleReduction, .25f, .88f);
                Vector3 side = Vector3.Cross(direction, Mathf.Abs(direction.y) < .9f ? Vector3.up : Vector3.right).normalized;
                Vector3 transverse = Vector3.Cross(direction, side);
                float run = height * scale;
                var line = new Vector3[v + 1];
                for (int j = 0; j <= v; j++)
                {
                    float t = j / (float)v;
                    line[j] = root + direction * run * t + side * (bend * run * t * (1f - t));
                }
                Tube(line, width * scale, width * scale * shrink * .85f, angle, depth / (max + 1f), (depth + 1f) / (max + 1f));
                if (depth == max)
                {
                    // A paired finial leaf at each tip, not a separate renderer.
                    int first = positions.Count;
                    for (int j = 0; j <= 5; j++)
                    {
                        float t = j / 5f, lobe = Mathf.Sin(Mathf.PI * t);
                        for (int i = 0; i <= 2; i++)
                        {
                            float w = i - 1f;
                            Vector3 p = line[v] + direction * (length * t) + side * (w * (.025f + lobe) * length * .23f);
                            p += transverse * (thick * lobe * (1f - w * w));
                            Point(p, i * .5f, t, 1, angle, Mathf.Abs(w));
                        }
                    }
                    Stitch(first, 2, 5);
                    return;
                }
                float inclination = Mathf.Clamp(s.branchingAngle, 5, 85) * Mathf.Deg2Rad;
                for (int i = 0; i < forks; i++)
                {
                    float a = angle + Tau * i / forks + twist;
                    Vector3 outward = side * Mathf.Cos(a) + transverse * Mathf.Sin(a);
                    Vector3 d = (direction * Mathf.Cos(inclination) + outward * Mathf.Sin(inclination)).normalized;
                    Branch(line[v], d, depth + 1, scale * shrink, a + s.branchRotation * Mathf.Deg2Rad);
                }
            }
        }
    }
}
