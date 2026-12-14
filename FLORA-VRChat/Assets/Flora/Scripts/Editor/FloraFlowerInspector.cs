using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Flora
{
    [CustomEditor(typeof(FloraFlowerSpec))]
    sealed class FloraFlowerInspector : Editor
    {
        Mesh preview;
        Editor meshInspector;
        string notice;
        FloraFlowerSpec Spec => (FloraFlowerSpec)target;

        void ClearPreview()
        {
            if (meshInspector) DestroyImmediate(meshInspector);
            if (preview) DestroyImmediate(preview);
            meshInspector = null; preview = null;
        }
        void OnDisable() => ClearPreview();
        public override bool HasPreviewGUI() => meshInspector != null;
        public override void OnPreviewGUI(Rect rect, GUIStyle background)
        {
            if (meshInspector) meshInspector.OnPreviewGUI(rect, background);
        }
        public override void OnInteractivePreviewGUI(Rect rect, GUIStyle background)
        {
            if (meshInspector) meshInspector.OnInteractivePreviewGUI(rect, background);
        }

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector()) { ClearPreview(); notice = null; }
            EditorGUILayout.Space();
            if (GUILayout.Button("Load family defaults (keep material and seed)"))
            {
                FloraFlowerSpec preset = FloraGeometry.Default(Spec.family, Spec.seed);
                string savedName = Spec.name;
                try
                {
                    preset.material = Spec.material;
                    Undo.RecordObject(Spec, "Load FLORA defaults");
                    EditorUtility.CopySerialized(preset, Spec); Spec.name = savedName;
                    EditorUtility.SetDirty(Spec); ClearPreview(); notice = null;
                }
                finally { DestroyImmediate(preset); }
            }
            if (GUILayout.Button("Generate / regenerate mesh preview"))
            {
                ClearPreview(); notice = null;
                try
                {
                    preview = FloraGeometry.Build(Spec);
                    preview.hideFlags = HideFlags.HideAndDontSave;
                    meshInspector = CreateEditor(preview);
                    Repaint();
                }
                catch (Exception e) { ClearPreview(); notice = e.Message; }
            }
            if (preview)
                EditorGUILayout.HelpBox(preview.vertexCount + " vertices  /  " + preview.GetIndexCount(0) / 3 +
                    " triangles. Drag the Inspector preview to orbit.", MessageType.Info);
            if (GUILayout.Button("Bake / update mesh…")) BakeFromDialog(false);
            using (new EditorGUI.DisabledScope(!Spec.material))
                if (GUILayout.Button("Bake mesh + new prefab…")) BakeFromDialog(true);
            if (!Spec.material) EditorGUILayout.HelpBox("Assign a material to enable prefab creation.", MessageType.Info);
            if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, MessageType.Warning);
        }

        void BakeFromDialog(bool withPrefab)
        {
            string path = EditorUtility.SaveFilePanelInProject("FLORA • mesh asset", Spec.name + "_Mesh", "asset",
                "Select the existing baked Mesh to refresh its references, or choose a new name.");
            if (string.IsNullOrEmpty(path)) return;
            notice = null;
            try
            {
                Mesh mesh = FloraGeometry.Bake(Spec, path);
                if (!withPrefab) { EditorGUIUtility.PingObject(mesh); return; }
                string directory = Path.GetDirectoryName(path).Replace('\\', '/');
                string targetPath = AssetDatabase.GenerateUniqueAssetPath(directory + "/" + Spec.name + ".prefab");
                FloraGeometry.ValidatePath(targetPath, ".prefab");
                GameObject go = new GameObject(Spec.name);
                try
                {
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = Spec.material;
                    var saved = PrefabUtility.SaveAsPrefabAsset(go, targetPath);
                    if (!saved) throw new IOException("Mesh baked, but prefab creation failed.");
                    EditorGUIUtility.PingObject(saved);
                }
                finally { DestroyImmediate(go); }
            }
            catch (Exception e) { notice = e.Message; }
        }
    }
}
