#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Flora.EditorTools
{
    public static class FloraPolishCapture
    {
        const string World = "Assets/Flora/Scenes/Flora_World.unity";
        const string Output = "Assets/Flora/Documentation/screenshots/polish/baseline/";
        const int Width = 1920, Height = 1080;

        // Provisional builder-local poses pending ARCHITECTURE.md. Eye height 1.6 m.
        static readonly (string name, float z, float aimY, float aimZ)[] Views = {
            ("spawn", -2.6f, 1.54f, 3), ("garden", 9, 1.7f, 15),
            ("cathedral", 23, 5, 31), ("core-near", 45, 7.4f, 52),
            ("core-far", 36, 7.4f, 52), ("silent-bloom", 65, .9f, 72)
        };

        // Post-envelope R values, not recorded AudioLink samples.
        static readonly (string name, float[] values)[] States = {
            ("idle", new float[12]),
            ("bass-hold", new float[]{.45f,.85f,0,0,0,0,0,0,0,0,.4f,0}),
            ("kick-000", Kick(1)), ("kick-150", Kick(.42f)), ("kick-400", Kick(.10f)),
            ("hi-hat", new float[]{0,0,0,0,0,.5f,.75f,0,0,1,.2f,0}),
            ("full-mix", new float[]{.6f,.8f,.45f,.65f,.42f,.52f,.65f,.8f,.55f,.7f,.8f,.7f})
        };
        static float[] Kick(float level) => new float[]{0,0,0,0,0,0,0,level,0,0,0,0};

        [MenuItem("Tools/FLORA/Capture polish baseline")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(World))
                throw new InvalidOperationException("Requires Edit mode and the baked " + World);
            if (Directory.Exists(Output) && Directory.EnumerateFiles(Output, "*.png").Any())
                throw new IOException("Archive the previous baseline before capturing again.");

            var scene = EditorSceneManager.OpenPreviewScene(World);
            var copies = new Dictionary<Material, Material>();
            var previous = RenderTexture.active;
            RenderTexture target = null;
            Texture2D bus = null, frame = null;
            try
            {
                var root = scene.GetRootGameObjects().Single(o => o.name.Contains("HARMONIC GEOMETRY"));
                var manager = new SerializedObject(root.GetComponentsInChildren<MonoBehaviour>(true)
                    .Single(m => m && m.GetType().Name == "FloraAudioManager"));
                var cam = root.GetComponentsInChildren<Camera>(true).Single(c => c.name == "World reference camera");
                cam.enabled = false;
                cam.scene = scene;
                cam.stereoTargetEye = StereoTargetEyeMask.None;
                cam.aspect = Width / (float)Height;
                target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Default, cam.allowMSAA ? Mathf.Max(1, QualitySettings.antiAliasing) : 1);
                cam.targetTexture = target;
                frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                bus = new Texture2D(12, 1, TextureFormat.RGBAHalf, false, true)
                    {filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp};
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    var slots = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        var source = slots[i];
                        if (!source || !source.HasProperty("_FloraBus")) continue;
                        if (!source.shader.isSupported || ShaderUtil.ShaderHasError(source.shader))
                            throw new InvalidOperationException("Invalid shader on " + source.name);
                        if (!copies.TryGetValue(source, out var copy))
                        {
                            copy = new Material(source) {hideFlags = HideFlags.HideAndDontSave};
                            copies.Add(source, copy);
                            copy.SetTexture("_FloraBus", bus);
                            copy.SetFloat("_FloraSpeed", manager.FindProperty("animationSpeed").floatValue);
                            copy.SetFloat("_FloraBrightness", manager.FindProperty("brightness").floatValue);
                        }
                        slots[i] = copy;
                        changed = true;
                    }
                    if (changed) renderer.sharedMaterials = slots;
                }
                if (copies.Count == 0) throw new InvalidOperationException("No FLORA bus materials found.");
                Directory.CreateDirectory(Output);
                var tiers = new[] {"Low","Medium","High"};
                bool reduced = manager.FindProperty("reduceMotion").boolValue;
                for (int tier = 0; tier < tiers.Length; tier++)
                {
                    Show(manager, "mediumDetails", tier >= 1);
                    Show(manager, "highDetails", tier >= 2);
                    Show(manager, "particleRoots", tier > 0 && !reduced && manager.FindProperty("particlesEnabled").boolValue);
                    uint seed = 144;
                    foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
                    {
                        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.randomSeed = seed++;
                        ps.Simulate(10, false, true, true);
                    }
                    bool waves = tier > 0 && !reduced && manager.FindProperty("shockwaves").boolValue;
                    foreach (var mat in copies.Values)
                        mat.SetVector("_FloraState", new Vector4(manager.FindProperty("reactionIntensity").floatValue,
                            reduced ? .14f : 1, waves ? 1 : 0, tier));
                    Canvas.ForceUpdateCanvases();
                    foreach (var view in Views)
                    {
                        var eye = root.transform.TransformPoint(0, 1.6f, view.z);
                        cam.transform.position = eye;
                        cam.transform.LookAt(root.transform.TransformPoint(0, view.aimY, view.aimZ));
                        foreach (var mat in copies.Values)
                            mat.SetVector("_FloraLocalPlayerPos", new Vector4(eye.x,eye.y,eye.z,1));
                        foreach (var state in States)
                        {
                            for (int i = 0; i < 12; i++) bus.SetPixel(i, 0, new Color(state.values[i],0,0,0));
                            bus.Apply(false, false);
                            cam.Render();
                            RenderTexture.active = target;
                            frame.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                            RenderTexture.active = previous;
                            File.WriteAllBytes(Output + tiers[tier] + "_" + view.name + "_" + state.name + ".png",
                                frame.EncodeToPNG());
                        }
                    }
                }
                Debug.Log("FLORA editor baseline written to " + Output);
            }
            finally
            {
                RenderTexture.active = previous;
                EditorSceneManager.ClosePreviewScene(scene);
                if (target) RenderTexture.ReleaseTemporary(target);
                foreach (var mat in copies.Values) Object.DestroyImmediate(mat);
                if (bus) Object.DestroyImmediate(bus);
                if (frame) Object.DestroyImmediate(frame);
            }
        }

        static void Show(SerializedObject manager, string field, bool active)
        {
            var objects = manager.FindProperty(field);
            for (int i = 0; i < objects.arraySize; i++)
            {
                var go = objects.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                if (!go || EditorUtility.IsPersistent(go) || go.scene != ((Component)manager.targetObject).gameObject.scene)
                    throw new InvalidOperationException($"Invalid preview reference {field}[{i}]");
                go.SetActive(active);
            }
        }
    }
}
#endif
