#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Flora
{
    // Authoring data stays in Editor: the built world needs no custom MonoBehaviour.
    [CreateAssetMenu(fileName = "FloraWorldRecipe", menuName = "FLORA/World recipe")]
    public sealed class FloraWorldRecipe : ScriptableObject
    {
        public enum Detail { Low, Medium, High }
        [Header("World • bake a new scene to apply setup changes")]
        public int seed = 144;
        [Range(.8f, 1.5f)] public float globalScale = 1f;
        [Range(0, 360)] public float environmentRotation;
        public Color background = new Color32(5,5,5,255);
        public Color ambient = new Color32(17,17,17,255);
        [Range(0,.05f)] public float fogDensity = .015f;
        [Range(0,1.5f)] public float lightIntensity = .32f;
        [Header("Garden")]
        [Range(6,32)] public int flowerDensity = 15;
        [Range(4,8)] public float distributionRadius = 7.2f;
        [Range(2,12)] public int ringCount = 6;
        [Range(0,1)] public float floorWaveIntensity = .15f;
        [Range(12,360)] public int particleDensity = 135;
        public bool enableParticles = true;
        [Header("Sculptures • leave empty for original defaults")]
        public FloraFlowerSpec fibonacci, rose, superformula, spiral, branch;
        [Header("Playback • optional; empty uses generated demonstration")]
        public AudioClip music;
        [Range(0,2)] public float animationSpeed = .7f;
        [Range(0,2)] public float audioIntensity = .85f;
        [Range(.1f,2)] public float brightness = .92f;
        public bool enableShockwaves = true, reduceMotion;
        public Detail quality = Detail.Medium;
    }

    [CustomEditor(typeof(FloraWorldRecipe))]
    sealed class FloraWorldRecipeInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Builds into a fresh Generated folder; no existing scene is overwritten. Open the saved FLORA scene alone before Play or SDK testing.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
                if (GUILayout.Button("Build new world", GUILayout.Height(30))) FloraWorldBuilder.Build((FloraWorldRecipe)target);
        }
    }
}
#endif
